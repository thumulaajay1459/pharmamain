import { Component, OnInit } from '@angular/core';
import { ApiService } from '../../services/api.service';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-supplier-drug-requests',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './drug-requests.component.html',
  styleUrl: './drug-requests.component.scss'
})
export class DrugRequestsComponent implements OnInit {
  requests: Array<any> = [];
  loading = true;
  error = '';
  success = '';

  priceForm: { [id: number]: number } = {};
  priceLoading: { [id: number]: boolean } = {};
  priceError: { [id: number]: string } = {};

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.loadRequests();
  }

  loadRequests() {
    this.loading = true;
    this.api.getSupplierDrugRequests().subscribe({
      next: (res) => {
        this.requests = res;
        this.loading = false;
      },
      error: (err) => {
        this.error = err?.error?.message || 'Failed to load drug requests.';
        this.loading = false;
      }
    });
  }

  acceptRequest(id: number) {
    const price = this.priceForm[id];
    if (!price || price <= 0) {
      this.priceError[id] = 'Please enter a valid price.';
      return;
    }
    this.priceLoading[id] = true;
    this.api.markRequestAsSuppliedWithPrice(id, price).subscribe({
      next: (res) => {
        this.success = res.message || 'Request accepted.';
        this.priceLoading[id] = false;
        this.loadRequests();
      },
      error: (err) => {
        this.priceError[id] = err?.error?.message || 'Failed to accept request.';
        this.priceLoading[id] = false;
      }
    });
  }
}
