# TaskTracker — Learning log

Revision notes and interview questions, one section per phase. Skim the TL;DRs before an interview;
answer the questions out loud without looking, then check.

---

## Phase 3 — TaskItems + Tags (joins, projection, N+1, pagination)

**Built:** Tags CRUD, TaskItems CRUD nested under projects, tag assignment (many-to-many, full replacement),
status filter + case-insensitive search, offset pagination with `PagedResponse<T>`, 409 via `ConflictException`,
enums as strings, SQL logging in Development.
**Verified:** 2026-12-21 — 54/54 automated checks against the running API + generated SQL confirmed in logs.

### Revision notes

**1. SQL joins**
- `INNER JOIN` = only rows with a match on both sides. `LEFT JOIN` = every left row; right side NULL when no match.
- Many-to-many = two hops through the join table: `task_items → task_item_tags → tags`.
- Joins multiply rows: a task with 3 tags comes back as 3 rows; EF stitches them back into one object.
- Projecting `t.Tags` gives a `LEFT JOIN` so untagged tasks still appear (with `tags: []`).

**2. Include vs projection**
- Reads → `Select` into a DTO via an `Expression<Func<TEntity, TDto>>`: only needed columns, no tracking, no `AsNoTracking` needed.
- Writes on related data → `Include` (tracked). We use it only in `AssignTagsAsync`, because EF must know the
  current tags to compute the join-table INSERTs/DELETEs.
- A plain C# method inside `Select` can't be translated: nested data silently breaks or runs client-side.

**3. N+1**
- 1 query for the list + 1 per item, usually hidden by lazy loading inside a loop. We have lazy loading **off**.
- Fix: one projected query (JOIN), or one `WHERE id = ANY(@ids)` query for a batch of ids (as in AssignTags).
- Detect it: SQL logging (`Microsoft.EntityFrameworkCore.Database.Command: Information`), count queries per request.

**4. Cartesian explosion / AsSplitQuery**
- Two *sibling* collection joins multiply each other: 50 tasks × 20 members = 1,000 rows.
- `AsSplitQuery()` = one SQL query per collection: no multiplication, but more round-trips and no consistent snapshot.
- One collection (our case) → single query is correct.

**5. Pagination**
- Offset: `ORDER BY ... LIMIT n OFFSET k` — simple, supports "page N", cost grows with offset, rows can shift between pages.
- Keyset: `WHERE (due_date, id) > (@lastDue, @lastId) LIMIT n` — fast at any depth, only next/previous.
- Always `OrderBy` + unique tie-breaker (`ThenBy(Id)`) or pages overlap/skip. Cap `pageSize` (100).
- With a collection projection, EF pages tasks in a **subquery first**, then LEFT JOINs tags — so `LIMIT` counts tasks, not tag rows.
- `totalCount` is a separate `SELECT count(*)` — a second round-trip, can be expensive on huge tables.
- Postgres sorts NULLs **last** in ASC; SQL Server sorts them **first**.

**6. IQueryable vs IEnumerable**
- `IQueryable` = expression tree → provider translates to SQL. `IEnumerable` = in-memory delegates.
- The switch happens silently at `ToList()`, `AsEnumerable()`, `foreach`. Filtering after it = loaded too much.
- Enumerating a query twice runs it twice.

**7. UTC / DateTimeOffset**
- API accepts `DateTimeOffset` (offset is explicit) → `.UtcDateTime` (Kind=Utc, required by Npgsql for `timestamptz`) → stored as UTC → returned with `Z`.
- `timestamptz` does **not** store the offset; it normalises to UTC.
- Never `DateTime.Now` on a server. Exception: future local events (store local time + time zone ID).

**8. API details from this phase**
- 409 Conflict for duplicate names: app-level `AnyAsync` check (friendly message) + unique index (real guarantee; concurrent requests can still race → backlog: map Postgres `23505`).
- Validate parent exists (`AnyAsync`) before inserting a child → 404, not an FK-violation 500.
- `[EnumDataType]` is needed even with `JsonStringEnumConverter`: integers like `99` are accepted otherwise.
- `PUT /tasks/{id}/tags` = idempotent full replacement; `[]` removes all.
- Shallow nesting: `/projects/{projectId}/tasks` for list/create, `/tasks/{id}` for everything else.
- Changing only a many-to-many link doesn't mark the parent row Modified → `UpdatedAtUtc` not bumped.

**9. Bugs fixed after Phase 3 (lessons)**
- DTO `[MaxLength]` must equal the column's `HasMaxLength`. Project description allowed 1000 but the column is
  `varchar(500)` → Postgres `22001 value too long` → 500. Validation that is looser than the DB is not validation.
- `AllowInputFormatterExceptionMessages = false`: malformed JSON returns "The input was not valid." instead of the
  serializer message, which exposed internal type names. Small information disclosure — still worth closing.

### Interview questions

1. Explain INNER vs LEFT JOIN with an example. Which one does EF generate for a collection projection, and why?
2. How is a many-to-many relationship stored in a relational database? Write the SQL to get all tags of one task.
3. When do you use `Include` and when do you use `Select` projection? What does each cost?
4. What is the N+1 problem? How do you detect it and how do you fix it? Why is lazy loading dangerous here?
5. What is cartesian explosion? When would you use `AsSplitQuery`, and what are its downsides?
6. Offset vs keyset pagination: how does each work, and when would you pick which?
7. Why must you order by a unique column before paging? Give a concrete failure.
8. What is the difference between `IQueryable<T>` and `IEnumerable<T>`? Show a bug caused by mixing them.
9. How do you store and return dates in an API? Why `DateTimeOffset` on input? What is `timestamptz`?
10. A unique index exists and you also check `AnyAsync` before insert. Why both? What can still go wrong?
11. Why `PUT` for assigning tags instead of `POST`? What does idempotent mean?
12. With `pageSize=20`, a page sometimes contains fewer than 20 tasks and some tasks show only part of their tags. What would you check first? (Hint: where is `LIMIT` relative to the JOIN?)
13. How would you make the title search fast on a table with millions of rows in Postgres?
14. Why does `GET /projects/{id}/tasks` return 404 for an unknown project instead of an empty list?

<details><summary>Short answers</summary>

1. INNER = only matches; LEFT = all left rows + NULLs. EF uses LEFT so tasks with zero tags still come back.
2. A join table with two FKs (`task_item_id`, `tag_id`) and a composite PK. `SELECT g.* FROM tags g JOIN task_item_tags tt ON tt.tag_id = g.id WHERE tt.task_item_id = @id;`
3. Projection for reads (fewer columns, no tracking). `Include` only when you'll modify related entities (tracked, full rows).
4. One query per item in a loop. Detect with SQL logs; fix with a JOIN/projection or a batched `IN/ANY` query. Lazy loading fires queries implicitly when a navigation is touched.
5. Sibling collection joins multiply rows. Use `AsSplitQuery` with 2+ collections; downsides: more round-trips, no consistent snapshot without a transaction.
6. Offset skips k rows (page numbers, small/medium data); keyset continues after the last seen key (infinite scroll, large tables, stable under inserts).
7. Ties in a non-unique sort column can come back in any order per query → the same row on two pages, others never shown.
8. `IQueryable` translates to SQL; `IEnumerable` runs in memory. `db.Items.AsEnumerable().Where(...).Take(20)` loads the whole table.
9. Store UTC (`timestamptz`), accept `DateTimeOffset`, return ISO 8601 with `Z`. `timestamptz` normalises to UTC and does not keep the offset.
10. `AnyAsync` gives a friendly 409; the index is the real guarantee. Two concurrent requests can both pass the check → the index throws `DbUpdateException` (23505) → should be mapped to 409.
11. The body is the complete desired state; sending it twice gives the same result (idempotent). `POST` implies creating something new each time.
12. Check the generated SQL: `LIMIT/OFFSET` must be in a subquery on tasks **before** the LEFT JOIN, otherwise the limit cuts tag rows.
13. `ILIKE` + a `pg_trgm` GIN index (or full-text search with `tsvector` for word search). A leading-`%` `LIKE` can't use a B-tree index.
14. An empty 200 hides client bugs (wrong id). The resource in the path doesn't exist → 404.
</details>
