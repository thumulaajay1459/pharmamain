import { Injectable } from '@angular/core';
import { CanActivate, Router, ActivatedRouteSnapshot, RouterStateSnapshot, UrlTree } from '@angular/router';
import { Observable } from 'rxjs';

@Injectable({ providedIn: 'root' })
export class AuthGuard implements CanActivate {
  constructor(private router: Router) {}

  canActivate(
    route: ActivatedRouteSnapshot,
    state: RouterStateSnapshot
  ): boolean | UrlTree | Observable<boolean | UrlTree> | Promise<boolean | UrlTree> {
    const token = localStorage.getItem('authToken');
    if (!token) {
      // Not logged in
      return this.router.createUrlTree(['/login']);
    }
    // Check token expiration
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      // Check for exp (expiration) claim
      if (payload.exp && Date.now() >= payload.exp * 1000) {
        localStorage.removeItem('authToken');
        return this.router.createUrlTree(['/login']);
      }
      const role = (payload.role || payload.Role || '').toLowerCase();
      const url = state.url;
      if (url.includes('admin-dashboard') && role !== 'admin') {
        return this.router.createUrlTree(['/login']);
      }
      if (url.includes('doctor-dashboard') && role !== 'doctor') {
        return this.router.createUrlTree(['/login']);
      }
      if (url.includes('supplier-dashboard') && role !== 'supplier') {
        return this.router.createUrlTree(['/login']);
      }
      // Authenticated and correct role
      return true;
    } catch {
      // Invalid token
      localStorage.removeItem('authToken');
      return this.router.createUrlTree(['/login']);
    }
  }
}
