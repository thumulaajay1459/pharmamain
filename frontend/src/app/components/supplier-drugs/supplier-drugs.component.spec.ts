import { HttpClientTestingModule } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { SupplierDrugsComponent } from './supplier-drugs.component';

describe('SupplierDrugsComponent', () => {
  let component: SupplierDrugsComponent;
  let fixture: ComponentFixture<SupplierDrugsComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [SupplierDrugsComponent, HttpClientTestingModule]
    })
    .compileComponents();

    fixture = TestBed.createComponent(SupplierDrugsComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
