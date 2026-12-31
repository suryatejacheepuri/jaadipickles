import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL } from '../api/api';

export interface AdminStaffListItem {
  readonly id: string;
  readonly fullName: string;
  readonly mobileNumber: string;
  readonly status: string;
  readonly lastLoginAtUtc: string | null;
  readonly createdAtUtc: string;
}

export interface CreateStaffRequest {
  readonly fullName: string;
  readonly mobileNumber: string;
  readonly password: string;
  readonly confirmPassword: string;
}

export interface ResetStaffPasswordRequest {
  readonly password: string;
  readonly confirmPassword: string;
}

@Injectable({ providedIn: 'root' })
export class AdminStaffService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);

  list(): Promise<readonly AdminStaffListItem[]> {
    return firstValueFrom(this.http.get<readonly AdminStaffListItem[]>(`${this.api}/admin/staff`));
  }

  create(body: CreateStaffRequest): Promise<AdminStaffListItem> {
    return firstValueFrom(this.http.post<AdminStaffListItem>(`${this.api}/admin/staff`, body));
  }

  suspend(id: string): Promise<AdminStaffListItem> {
    return firstValueFrom(this.http.post<AdminStaffListItem>(`${this.api}/admin/staff/${id}/suspend`, {}));
  }

  reactivate(id: string): Promise<AdminStaffListItem> {
    return firstValueFrom(this.http.post<AdminStaffListItem>(`${this.api}/admin/staff/${id}/reactivate`, {}));
  }

  resetPassword(id: string, body: ResetStaffPasswordRequest): Promise<void> {
    return firstValueFrom(this.http.put<void>(`${this.api}/admin/staff/${id}/password`, body));
  }
}