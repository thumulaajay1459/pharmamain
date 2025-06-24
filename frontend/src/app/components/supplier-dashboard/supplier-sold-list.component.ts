import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ApiService } from '../../services/api.service';

@Component({
  selector: 'app-supplier-sold-list',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './supplier-sold-list.component.html',
  styleUrls: ['./supplier-sold-list.component.scss']
})
export class SupplierSoldListComponent implements OnInit {
  soldDrugs: any[] = [];
  loading = false;
  error = '';

  constructor(private api: ApiService) {}

  ngOnInit() {
    this.loading = true;
    this.api.getSupplierSoldDrugs().subscribe({
      next: (data) => {
        this.soldDrugs = data;
        this.loading = false;
      },
      error: (err) => {
        this.error = err.error?.message || 'Failed to load sold drugs.';
        this.loading = false;
      }
    });
  }
}
