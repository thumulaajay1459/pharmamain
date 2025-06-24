import { Injectable } from '@angular/core';
import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Observable } from 'rxjs';
import { tap } from 'rxjs/operators';
import { decodeJwtToken } from '../utils/jwt';

@Injectable({
  providedIn: 'root'
})
export class ApiService {
  private apiUrl = 'http://localhost:5052/api'; 

  constructor(private http: HttpClient) { }

  private getAuthHeaders(): HttpHeaders {
    const token = localStorage.getItem('authToken');
    return new HttpHeaders({
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    });
  }

  login(username: string, password: string): Observable<unknown> {
    return this.http.post(`${this.apiUrl}/auth/login`, { username, password })
      .pipe(
        tap((response: any) => {
          if (response.token) {
            const decodedToken = decodeJwtToken(response.token);
            console.log('Decoded JWT Token (login):', decodedToken); // Debug log
            const anyToken = decodedToken as Record<string, unknown>;
            localStorage.setItem('authToken', response.token);
            localStorage.setItem('user', JSON.stringify({
              username: anyToken["username"] as string || username,
              role: anyToken["role"] as string || anyToken["Role"] as string || response.role
            }));
            // Store SupplierId if present (check both casings)
            const supplierId = anyToken["SupplierId"] || anyToken["supplierId"];
            if (supplierId) {
              localStorage.setItem('supplierId', supplierId as string);
            }
            // Fetch and store doctorId if role is Doctor
            if ((anyToken["role"] || anyToken["Role"]) === 'Doctor') {
              this.getDoctorProfile().subscribe(profile => {
                if (profile && (profile as any).id) {
                  localStorage.setItem('doctorId', (profile as any).id.toString());
                }
              });
            }
          }
        })
      );
  }

  register(data: { username: string; password: string; role: string; email: string }): Observable<unknown> {
    return this.http.post(`${this.apiUrl}/auth/register`, data)
      .pipe(
        tap((response: any) => {
          if (response.token) {
            const decodedToken = decodeJwtToken(response.token);
            console.log('Decoded JWT Token (register):', decodedToken); // Debug log
            const anyToken = decodedToken as Record<string, unknown>;
            localStorage.setItem('authToken', response.token);
            localStorage.setItem('user', JSON.stringify({
              username: anyToken["username"] as string || data.username,
              role: anyToken["role"] as string || anyToken["Role"] as string || data.role
            }));
            
            const supplierId = anyToken["SupplierId"] || anyToken["supplierId"];
            if (supplierId) {
              localStorage.setItem('supplierId', supplierId as string);
            }
          }
        })
      );
  }

  logout() {
    localStorage.removeItem('authToken');
    localStorage.removeItem('user');
    localStorage.removeItem('supplierId');
  }

  getSupplierDrugs(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/supplier/drugs`, {
      headers: this.getAuthHeaders()
    });
  }

  addDrug(drug: any): Observable<any> {
    return this.http.post(`${this.apiUrl}/supplier/drugs`, drug, {
      headers: this.getAuthHeaders()
    });
  }

  deleteDrug(drugId: number): Observable<any> {
    return this.http.delete(`${this.apiUrl}/supplier/drugs/${drugId}`, {
      headers: this.getAuthHeaders()
    });
  }

  getSupplierInfo(): Observable<any> {
    const token = localStorage.getItem('authToken');
    return this.http.get(`${this.apiUrl}/suppliers/me`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  getTotalOrdersForSupplier(): Observable<{ totalOrders: number }> {
    const token = localStorage.getItem('authToken');
    return this.http.get<{ totalOrders: number }>(`${this.apiUrl}/orders/supplier/total`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  getSupplierSalesReport() {
    const token = localStorage.getItem('authToken');
    return this.http.get(`${this.apiUrl}/orders/supplier/sales-report`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  getSupplierOrderDetails(): Observable<any[]> {
    const token = localStorage.getItem('authToken');
    return this.http.get<any[]>(`${this.apiUrl}/orders/supplier/details`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  getSupplierDrugRequests(): Observable<any[]> {
    const token = localStorage.getItem('authToken');
    return this.http.get<any[]>(`${this.apiUrl}/medicinerequest/supplier`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  markRequestAsSupplied(id: number): Observable<any> {
    const token = localStorage.getItem('authToken');
    return this.http.put(`${this.apiUrl}/medicinerequest/${id}/supply`, {}, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  markRequestAsSuppliedWithPrice(id: number, price: number): Observable<any> {
    const token = localStorage.getItem('authToken');
    return this.http.put(`${this.apiUrl}/medicinerequest/${id}/supply`, { price }, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  getAllAvailableDrugs(): Observable<any[]> {
    const token = localStorage.getItem('authToken');
    return this.http.get<any[]>(`${this.apiUrl}/drugs`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  requestMedicine(data: { medicineName: string; quantity: number }): Observable<any> {
    // Use new doctor-specific endpoint
    return this.http.post(`${this.apiUrl}/doctor/drug-requests`, data, {
      headers: this.getAuthHeaders()
    });
  }

  getExpiredDrugs(): Observable<any[]> {
    const token = localStorage.getItem('authToken');
    return this.http.get<any[]>(`${this.apiUrl}/drugs/expired`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  getDoctorMedicineRequests(): Observable<any[]> {
    const token = localStorage.getItem('authToken');
    return this.http.get<any[]>(`${this.apiUrl}/doctor/drug-requests`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  /**
   * Place an order as a doctor
   * @param doctorId Doctor's ID
   * @param items Array of { drugId, quantity }
   */
  placeDoctorOrder(doctorId: number, items: { drugId: number, quantity: number }[]): Observable<any> {
    return this.http.post(`${this.apiUrl}/doctor/orders`, { doctorId, items }, {
      headers: this.getAuthHeaders()
    });
  }

  /**
   * Get the current doctor's profile (including id)
   */
  getDoctorProfile(): Observable<any> {
    return this.http.get(`${this.apiUrl}/doctor/profile`, {
      headers: this.getAuthHeaders()
    });
  }

  /**
   * Get all orders for the current doctor
   */
  getDoctorOrders(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/doctor/orders/me`, {
      headers: this.getAuthHeaders()
    });
  }

  getSalesReport(): Observable<any> {
    const token = localStorage.getItem('authToken');
    return this.http.get(`${this.apiUrl}/drugs/sales-report`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  getSupplierSoldDrugs(): Observable<any[]> {
    // Use the correct endpoint for full order details (with doctor, drug name, etc.)
    return this.http.get<any[]>(`${this.apiUrl}/suppliers/sold-drugs`, {
      headers: this.getAuthHeaders()
    });
  }

  updateDrug(drug: any): Observable<any> {
    return this.http.put(`${this.apiUrl}/drugs/${drug.id}`, drug, {
      headers: this.getAuthHeaders()
    });
  }

  getDoctorOrdersSummary() {
    return this.http.get<any[]>(`${this.apiUrl}/doctors/orders-summary`, {
      headers: this.getAuthHeaders()
    });
  }

  getAllDrugs(): Observable<any[]> {
    const token = localStorage.getItem('authToken');
    return this.http.get<any[]>(`${this.apiUrl}/drugs`, {
      headers: new HttpHeaders({
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      })
    });
  }

  // Admin: Get all pending approvals (doctors/suppliers)
  getPendingApprovals(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/admin/approvals/pending`, {
      headers: this.getAuthHeaders()
    });
  }

  // Admin: Approve a user by userId
  approveUser(userId: number): Observable<any> {
    return this.http.post(`${this.apiUrl}/admin/approvals/approve/${userId}`, {}, {
      headers: this.getAuthHeaders()
    });
  }
}
