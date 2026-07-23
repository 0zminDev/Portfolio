import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

import { NavBar } from './layout/nav-bar/nav-bar';
import { SiteFooter } from './layout/site-footer/site-footer';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, NavBar, SiteFooter],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {}
