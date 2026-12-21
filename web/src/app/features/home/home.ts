import { Component } from '@angular/core';
import { MatCardModule } from '@angular/material/card';

/** Temporary landing page until the Projects feature exists. */
@Component({
  selector: 'app-home',
  imports: [MatCardModule],
  templateUrl: './home.html',
  styleUrl: './home.scss',
})
export class Home {}
