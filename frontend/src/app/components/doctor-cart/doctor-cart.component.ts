import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { Router, NavigationEnd, RouterLink } from '@angular/router';
import { filter } from 'rxjs/operators';

@Component({
  selector: 'app-doctor-cart',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './doctor-cart.component.html',
  styleUrls: ['./doctor-cart.component.scss']
})
export class DoctorCartComponent {
  cart: any[] = [];
  successMessage = '';
  errorMessage = '';
  loading = false;

  constructor(private api: ApiService, private router: Router) {
    // Listen for navigation to /cart to refresh cart
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd)
    ).subscribe((event: any) => {
      if (event.urlAfterRedirects === '/cart') {
        this.refreshCart();
      }
    });
  }

  ngOnInit() {
    this.refreshCart();
  }

  refreshCart() {
    const cartStr = localStorage.getItem('doctorCart');
    this.cart = cartStr ? JSON.parse(cartStr) : [];
  }

  updateCartQuantity(drugId: number, quantity: number) {
    const item = this.cart.find((item) => item.id === drugId);
    if (item) {
      // Only show error if out of range, but do NOT auto-update or reset
      if (quantity < 1 || quantity > item.quantity) {
        this.errorMessage = `Quantity for ${item.name} must be between 1 and ${item.quantity}.`;
        setTimeout(() => { this.errorMessage = ''; }, 3000);
        return;
      }
      item.orderQuantity = quantity;
      localStorage.setItem('doctorCart', JSON.stringify(this.cart));
      this.refreshCart();
    }
  }

  removeFromCart(drugId: number) {
    this.cart = this.cart.filter((item) => item.id !== drugId);
    localStorage.setItem('doctorCart', JSON.stringify(this.cart));
    this.refreshCart();
  }

  getCartTotal(): number {
    return this.cart.reduce((sum, item) => sum + item.price * item.orderQuantity, 0);
  }

  // Helper to check if cart has any invalid quantity
  hasInvalidQuantity(): boolean {
    return this.cart.some(item => !item.orderQuantity || item.orderQuantity < 1 || item.orderQuantity > item.quantity);
  }

  placeOrder() {
    if (this.cart.length === 0) return;
    this.successMessage = '';
    this.errorMessage = '';
    this.loading = true;

    // Validate cart quantities before placing order
    const invalidItem = this.cart.find(item => !item.orderQuantity || item.orderQuantity < 1 || item.orderQuantity > item.quantity);
    if (invalidItem) {
      this.errorMessage = `Cannot order more than available for ${invalidItem.name}. (Available: ${invalidItem.quantity}, Requested: ${invalidItem.orderQuantity})`;
      this.loading = false;
      return;
    }

    // Double-check all cart items before sending order (defensive)
    for (const item of this.cart) {
      if (!item.orderQuantity || item.orderQuantity < 1 || item.orderQuantity > item.quantity) {
        this.errorMessage = `Invalid quantity for ${item.name}.`;
        this.loading = false;
        return;
      }
    }

    // Get doctorId from localStorage user object
    const userStr = localStorage.getItem('user');
    let doctorId: number | undefined = undefined;
    if (userStr) {
      try {
        const user = JSON.parse(userStr);
        let idVal = user.doctorId || user.DoctorId || user.id || user.Id;
        if (typeof idVal === 'string') idVal = parseInt(idVal, 10);
        if (typeof idVal === 'number' && !isNaN(idVal)) doctorId = idVal;
      } catch {
        doctorId = undefined;
      }
    }
    const items = this.cart.map(item => ({ drugId: item.id, quantity: item.orderQuantity }));
    // If doctorId is a valid number, use it; otherwise, let backend infer from token
    const apiCall = (typeof doctorId === 'number')
      ? this.api.placeDoctorOrder(doctorId, items)
      : this.api.placeDoctorOrder(undefined as any, items);
    apiCall.subscribe({
      next: (res) => {
        this.successMessage = res?.message || 'Order placed successfully!';
        this.cart = [];
        localStorage.removeItem('doctorCart');
        this.loading = false;
        this.refreshCart();
      },
      error: (err) => {
        // Show backend error message if available (e.g., insufficient quantity)
        this.errorMessage = err?.error?.message || err?.message || 'Failed to place order.';
        this.loading = false;
      }
    });
  }
}
