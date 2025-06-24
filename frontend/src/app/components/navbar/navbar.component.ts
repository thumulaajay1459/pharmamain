import { Component, Input } from '@angular/core';
import { Router, RouterLink, RouterLinkActive } from '@angular/router';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../services/api.service';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive, FormsModule],
  templateUrl: './navbar.component.html',
  styleUrl: './navbar.component.scss'
})
export class NavbarComponent {
  @Input() role: string = '';
  cart: any[] = [];

  constructor(private router: Router, private api: ApiService) {}

  ngOnInit() {
    // Only show cart for doctors
    const user = localStorage.getItem('user');
    if (user && JSON.parse(user).role === 'doctor') {
      const cartStr = localStorage.getItem('doctorCart');
      this.cart = cartStr ? JSON.parse(cartStr) : [];
    } else {
      this.cart = [];
    }
  }

  get user(): { username: string; role: string } {
    const userStr = localStorage.getItem('user');
    return userStr ? JSON.parse(userStr) : { username: '', role: '' };
  }

  // Cart methods for navbar
  removeFromCart(drugId: number) {
    this.cart = this.cart.filter((item) => item.id !== drugId);
    localStorage.setItem('doctorCart', JSON.stringify(this.cart));
  }

  updateCartQuantity(drugId: number, quantity: number) {
    const item = this.cart.find((item) => item.id === drugId);
    if (item) {
      item.orderQuantity = quantity;
      localStorage.setItem('doctorCart', JSON.stringify(this.cart));
    }
  }

  getCartTotal(): number {
    return this.cart.reduce((sum, item) => sum + item.price * item.orderQuantity, 0);
  }

  placeOrder() {
    // Implement order logic here
  }

  logout() {
    this.api.logout();
    this.router.navigate(['/login']);
  }

  goToCart() {
    this.router.navigate(['/cart']);
  }
}
