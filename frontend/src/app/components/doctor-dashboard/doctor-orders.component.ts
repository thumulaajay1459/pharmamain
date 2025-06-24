import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ApiService } from '../../services/api.service';

@Component({
  selector: 'app-doctor-orders',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './doctor-orders.component.html',
  styleUrl: './doctor-orders.component.scss'
})
export class DoctorOrdersComponent implements OnInit {
  orders: any[] = [];

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.api.getDoctorOrders().subscribe({
      next: (orders) => {
        this.orders = orders;
      },
      error: (err) => {
        this.orders = [];
      }
    });
  }
}
