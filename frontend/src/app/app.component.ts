import { Component } from '@angular/core';
import { RouterOutlet, Router, NavigationEnd } from '@angular/router';
import { NavbarComponent } from './components/navbar/navbar.component';
import { CommonModule, NgIf } from '@angular/common';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, NavbarComponent, CommonModule, NgIf],
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.scss']
})
export class AppComponent {
  userRole: string = '';
  constructor(private router: Router) {
    this.setUserRole();
    this.router.events.subscribe(event => {
      if (event instanceof NavigationEnd) {
        this.setUserRole();
      }
    });
  }

  setUserRole() {
    const userStr = localStorage.getItem('user');
    this.userRole = userStr ? (JSON.parse(userStr).role || '').toLowerCase() : '';
  }

  showNavbar(): boolean {
    const path = window.location.pathname;
    return !!this.userRole && path !== '/login' && path !== '/register';
  }
}
