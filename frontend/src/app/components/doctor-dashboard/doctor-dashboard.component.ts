import { Component, OnInit, OnDestroy } from '@angular/core';
import { Router } from '@angular/router';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../services/api.service';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-doctor-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './doctor-dashboard.component.html',
  styleUrl: './doctor-dashboard.component.scss'
})
export class DoctorDashboardComponent implements OnInit, OnDestroy {
  drugs: any[] = [];
  loading = true;
  error = '';
  cart: any[] = [];
  medicineRequests: any[] = [];
  loadingRequests = false;
  requestsError = '';

  showModal = false;
  selectedDrug: any = null;
  modalQuantity: number = 1;
  modalError: string = '';

  private requestsInterval: any;
  showDashboard = false;

  constructor(private router: Router, private api: ApiService) {}

  ngOnInit() {
    const token = localStorage.getItem('authToken');
    if (!token) {
      this.router.navigate(['/login']);
      return;
    }
    try {
      const payload = JSON.parse(atob(token.split('.')[1]));
      const role = (payload.role || payload.Role || '').toLowerCase();
      if (role !== 'doctor') {
        this.router.navigate(['/login']);
        return;
      }
      this.showDashboard = true;
    } catch {
      this.router.navigate(['/login']);
    }

    // Use the correct ApiService method for /api/Drugs
    this.api.getAllDrugs().subscribe({
      next: (drugs: any[]) => {
        this.drugs = drugs;
        this.loading = false;
        // Load cart from localStorage on init
        const cartStr = localStorage.getItem('doctorCart');
        this.cart = cartStr ? JSON.parse(cartStr) : [];
      },
      error: (err: any) => {
        this.error = err?.error?.message || 'Failed to load drugs.';
        this.loading = false;
      }
    });
    this.loadMedicineRequests();
    this.requestsInterval = setInterval(() => {
      this.loadMedicineRequests();
    }, 10000); // 10 seconds
  }

  ngOnDestroy() {
    if (this.requestsInterval) {
      clearInterval(this.requestsInterval);
    }
  }

  loadMedicineRequests() {
    this.loadingRequests = true;
    this.api.getDoctorMedicineRequests().subscribe({
      next: (requests) => {
        this.medicineRequests = requests;
        this.loadingRequests = false;
      },
      error: (err) => {
        this.requestsError = err?.error?.message || 'Failed to load medicine requests.';
        this.loadingRequests = false;
      }
    });
  }

  addToCart(drug: any) {
    if (this.isInCart(drug.id)) return;
    let quantityStr = prompt(`Enter quantity for ${drug.name} (Available: ${drug.quantity}):`, '1');
    if (quantityStr === null) return; // Cancelled
    let quantity = parseInt(quantityStr, 10);
    if (isNaN(quantity) || quantity < 1) {
      alert('Please enter a valid quantity.');
      return;
    }
    if (quantity > drug.quantity) {
      alert(`Cannot order more than available stock (${drug.quantity}).`);
      return;
    }
    this.cart.push({ ...drug, orderQuantity: quantity });
    localStorage.setItem('doctorCart', JSON.stringify(this.cart));
  }

  removeFromCart(drugId: number) {
    this.cart = this.cart.filter((item) => item.id !== drugId);
    localStorage.setItem('doctorCart', JSON.stringify(this.cart));
  }

  updateCartQuantity(drugId: number, quantity: number) {
    const item = this.cart.find((item) => item.id === drugId);
    if (item) {
      // Prevent quantity less than 1 or more than available
      if (quantity < 1) quantity = 1;
      if (quantity > item.quantity) quantity = item.quantity;
      item.orderQuantity = quantity;
      localStorage.setItem('doctorCart', JSON.stringify(this.cart));
    }
  }

  // Check if a drug is already in the cart
  isInCart(drugId: number): boolean {
    return this.cart.some(item => item.id === drugId);
  }

  // Calculate cart total
  getCartTotal(): number {
    return this.cart.reduce((sum, item) => sum + item.price * item.orderQuantity, 0);
  }

  placeOrder() {
    // Implement order logic here, e.g., call an API endpoint
    // You may want to show a confirmation or loading state
  }

  goToMyOrders() {
    this.router.navigate(['/doctor-orders']);
  }

  goToRequestMedicine() {
    this.router.navigate(['/doctor-request-medicine']);
  }

  goToAnalytics() {
    this.router.navigate(['/doctor-analytics']);
  }

  openQuantityPrompt(drug: any) {
    let quantityStr = prompt(`Enter quantity for ${drug.name} (Available: ${drug.quantity})`, '1');
    if (quantityStr === null) return; // Cancelled
    let quantity = parseInt(quantityStr, 10);
    if (isNaN(quantity) || quantity < 1) {
      alert('Please enter a valid quantity greater than 0.');
      return;
    }
    if (quantity > drug.quantity) {
      alert(`Cannot order more than available stock (${drug.quantity}).`);
      return;
    }
    const exists = this.cart.find((item) => item.id === drug.id);
    if (!exists) {
      this.cart.push({ ...drug, orderQuantity: quantity });
      localStorage.setItem('doctorCart', JSON.stringify(this.cart));
    }
  }

  showQuantityInput(drug: any) {
    this.selectedDrug = drug;
    this.modalQuantity = 1;
    this.modalError = '';
    this.showModal = true;
  }

  closeModal() {
    this.showModal = false;
    this.selectedDrug = null;
    this.modalError = '';
  }

  confirmAddToCart() {
    if (!this.selectedDrug) return;
    const quantity = this.modalQuantity;
    if (!quantity || quantity < 1) {
      this.modalError = 'Please enter a valid quantity.';
      return;
    }
    if (quantity > this.selectedDrug.quantity) {
      this.modalError = `Cannot order more than available stock (${this.selectedDrug.quantity}).`;
      return;
    }
    this.cart.push({ ...this.selectedDrug, orderQuantity: quantity });
    localStorage.setItem('doctorCart', JSON.stringify(this.cart));
    this.closeModal();
  }
}
