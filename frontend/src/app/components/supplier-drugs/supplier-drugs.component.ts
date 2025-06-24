import { Component } from '@angular/core';
import { NgFor, NgIf, DatePipe, CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ApiService } from '../../services/api.service';
import { Router } from '@angular/router';

@Component({
  selector: 'app-supplier-drugs',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule],
  templateUrl: './supplier-drugs.component.html',
  styleUrl: './supplier-drugs.component.scss'
})
export class SupplierDrugsComponent {
  drugs: Array<{ id: number; name: string; quantity: number; price: number; expiryDate?: string; manufacturer?: string }> = [];
  addDrugForm: FormGroup | undefined;
  error: string = '';
  loading: boolean = false;
  supplierName: string = '';
  editingDrug: any = null;
  editDrugForm!: FormGroup;

  constructor(private api: ApiService, private fb: FormBuilder, private router: Router) {
    // Authorization check: Only allow if logged in and role is supplier
    const user = JSON.parse(localStorage.getItem('user') || '{}');
    if (!user || !user.role || user.role.toLowerCase() !== 'supplier') {
      this.router.navigate(['/login']);
      return;
    }
  }

  ngOnInit() {
    this.addDrugForm = this.fb.group({
      name: ['', Validators.required],
      quantity: [0, [Validators.required, Validators.min(1)]],
      price: [0, [Validators.required, Validators.min(0.01)]],
      expiryDate: ['', [Validators.required, this.expiryDateValidator]]
    });
    this.editDrugForm = this.fb.group({
      id: [null],
      name: ['', Validators.required],
      quantity: [0, [Validators.required, Validators.min(1)]],
      price: [0, [Validators.required, Validators.min(0.01)]],
      expiryDate: ['', Validators.required],
      manufacturer: ['']
    });
    this.loadDrugs();
    this.loadSupplierName();
  }

  loadDrugs() {
    this.loading = true;
    this.error = '';
    // Use /api/supplier/drugs endpoint
    this.api.getSupplierDrugs().subscribe({
      next: drugs => {
        this.drugs = drugs;
        this.loading = false;
      },
      error: err => {
        this.error = 'Failed to load drugs.';
        this.loading = false;
      }
    });
  }

  loadSupplierName() {
    // Try to get supplier name from localStorage or JWT (if available)
    const user = JSON.parse(localStorage.getItem('user') || '{}');
    this.supplierName = user.username || 'Supplier';
  }

  addDrug() {
    if (!this.addDrugForm || this.addDrugForm.invalid) return;
    this.error = '';
    const formValue = this.addDrugForm?.value;
    const drug = {
      name: formValue.name,
      quantity: formValue.quantity,
      price: formValue.price,
      expiryDate: formValue.expiryDate,
      manufacturer: this.supplierName,
      stockQuantity: formValue.quantity // Required by backend
    };
    this.loading = true;
    // Use /api/supplier/drugs endpoint
    this.api.addDrug(drug).subscribe({
      next: () => {
        this.loading = false;
        this.loadDrugs();
        this.addDrugForm?.reset({ quantity: 0, price: 0 });
      },
      error: err => {
        this.loading = false;
        this.error = err.error?.message || 'Failed to add drug. Please check your authorization and try again.';
        console.error('Error adding drug:', err);
      }
    });
  }

  deleteDrug(id: number) {
    this.error = '';
    // Use /api/supplier/drugs endpoint
    this.api.deleteDrug(id).subscribe({
      next: () => this.loadDrugs(),
      error: err => {
        this.error = 'Failed to delete drug.';
      }
    });
  }

  startEditDrug(drug: any) {
    this.editingDrug = { ...drug };
    this.editDrugForm.setValue({
      id: drug.id,
      name: drug.name,
      quantity: drug.quantity,
      price: drug.price,
      expiryDate: drug.expiryDate ? drug.expiryDate.substring(0, 10) : '',
      manufacturer: drug.manufacturer || this.supplierName
    });
  }

  submitEditDrug() {
    if (!this.editDrugForm.valid) return;
    this.loading = true;
    const updatedDrug = { ...this.editDrugForm.value };
    updatedDrug.stockQuantity = updatedDrug.quantity; // Ensure backend gets this field
    this.api.updateDrug(updatedDrug).subscribe({
      next: () => {
        this.loading = false;
        this.editingDrug = null;
        this.loadDrugs();
      },
      error: err => {
        this.loading = false;
        this.error = err.error?.message || 'Failed to update drug.';
      }
    });
  }

  cancelEditDrug() {
    this.editingDrug = null;
  }

  // Custom validator for expiry date
  expiryDateValidator(control: any) {
    if (!control.value) return null;
    const today = new Date();
    today.setHours(0, 0, 0, 0);
    const inputDate = new Date(control.value);
    if (inputDate < today) {
      return { expiryDateInvalid: true };
    }
    return null;
  }
}
