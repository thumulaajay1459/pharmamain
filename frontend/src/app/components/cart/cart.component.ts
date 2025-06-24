import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './cart.component.html',
  styleUrl: './cart.component.scss'
})
export class CartComponent {
  cart: any[] = [];
  isDoctor = false;

  constructor(private router: Router) {
    this.refreshCart();
    // Check if logged in as doctor
    const user = localStorage.getItem('user');
    this.isDoctor = !!user && JSON.parse(user).role === 'doctor';
    if (!this.isDoctor) {
      this.router.navigate(['/login']);
    }
  }

  refreshCart() {
    const cartStr = localStorage.getItem('doctorCart');
    let cart = cartStr ? JSON.parse(cartStr) : [];
    // Only show items that are not part of an order (no orderId property)
    this.cart = cart.filter((item: any) => !item.orderId);
  }

  goBack() {
    this.router.navigate(['/doctor-dashboard']);
  }

  removeFromCart(drugId: number) {
    this.cart = this.cart.filter((item) => item.id !== drugId);
    localStorage.setItem('doctorCart', JSON.stringify(this.cart));
    this.refreshCart();
  }

  updateCartQuantity(drugId: number, quantity: number) {
    const item = this.cart.find((item) => item.id === drugId);
    if (item) {
      item.orderQuantity = quantity;
      localStorage.setItem('doctorCart', JSON.stringify(this.cart));
      this.refreshCart();
    }
  }

  getCartTotal(): number {
    return this.cart.reduce((sum, item) => sum + item.price * item.orderQuantity, 0);
  }

  placeOrder() {
    // Implement order logic here
  }
}
