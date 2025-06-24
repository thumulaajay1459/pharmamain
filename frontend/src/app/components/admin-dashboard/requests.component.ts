import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-requests',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './requests.component.html',
  styleUrls: ['./requests.component.scss']
})
export class RequestsComponent implements OnInit {
  acceptedRequests: any[] = [];
  pendingRequests: any[] = [];
  loading = true;
  error = '';

  constructor(private http: HttpClient) {}

  ngOnInit() {
    this.http.get<any>('http://localhost:5052/api/medicinerequest/all-requests').subscribe({
      next: (data: any) => {
        // data is an array of requests with doctor info
        this.acceptedRequests = (data || []).filter((req: any) => req.status === 'Supplied' || req.isResolved);
        this.pendingRequests = (data || []).filter((req: any) => req.status !== 'Supplied' && !req.isResolved);
        this.loading = false;
      },
      error: err => {
        this.error = 'Failed to load requests.';
        this.loading = false;
      }
    });
  }
}
