/**
 * Shape shared by every environment file, so a missing or misspelled key in one of them
 * is a compile error instead of `undefined` at runtime.
 * Non-secret values only: everything here ends up in the JavaScript bundle sent to the browser.
 */
export interface EnvironmentConfig {
  readonly production: boolean;
  readonly appName: string;
  /** Relative on purpose: same origin as the app (dev proxy locally, reverse proxy in production). */
  readonly apiBaseUrl: string;
}
