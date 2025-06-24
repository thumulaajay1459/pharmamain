import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-doctor-analytics',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './doctor-analytics.component.html',
  styleUrl: './doctor-analytics.component.scss'
})
export class DoctorAnalyticsComponent implements OnInit {
  // Placeholder for analytics data
  loading = true;
  error = '';

  ngOnInit() {
    // TODO: Fetch analytics data for doctor
    this.loading = false;
  }
}
