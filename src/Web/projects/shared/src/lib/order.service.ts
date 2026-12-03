import { Inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_BASE_URL } from './api-config';
import {
  InitiateMpesaPaymentResponse,
  OrderDto,
  PaginatedOrders,
  PaymentResponse,
} from './models';

export interface OrdersResponse {
  orders: OrderDto[];
}

export interface OrderResponse {
  order: OrderDto;
}

export interface AdminOrdersResponse {
  orders: PaginatedOrders;
}

export interface PaymentsResponse {
  payments: PaymentResponse[];
}

@Injectable({ providedIn: 'root' })
export class OrderService {
  constructor(
    private readonly http: HttpClient,
    @Inject(API_BASE_URL) private readonly baseUrl: string,
  ) {}

  getMyOrders(): Observable<OrdersResponse> {
    return this.http.get<OrdersResponse>(
      `${this.baseUrl}/orders/customer/me`,
    );
  }

  getById(id: string): Observable<OrderResponse> {
    return this.http.get<OrderResponse>(`${this.baseUrl}/orders/id/${id}`);
  }

  getAdminOrders(
    pageIndex = 0,
    pageSize = 50,
  ): Observable<AdminOrdersResponse> {
    return this.http.get<AdminOrdersResponse>(
      `${this.baseUrl}/orders?pageIndex=${pageIndex}&pageSize=${pageSize}`,
    );
  }

  updateOrder(order: OrderDto): Observable<{ isSuccess: boolean }> {
    return this.http.put<{ isSuccess: boolean }>(`${this.baseUrl}/orders`, {
      order,
    });
  }
}

@Injectable({ providedIn: 'root' })
export class PaymentService {
  constructor(
    private readonly http: HttpClient,
    @Inject(API_BASE_URL) private readonly baseUrl: string,
  ) {}

  initiateMpesa(
    orderId: string,
    phoneNumber?: string,
  ): Observable<InitiateMpesaPaymentResponse> {
    return this.http.post<InitiateMpesaPaymentResponse>(
      `${this.baseUrl}/payments/mpesa/stkpush`,
      { orderId, phoneNumber: phoneNumber || null },
    );
  }

  getPayment(id: string): Observable<PaymentResponse> {
    return this.http.get<PaymentResponse>(
      `${this.baseUrl}/payments/${id}`,
    );
  }

  getOrderPayments(orderId: string): Observable<PaymentsResponse> {
    return this.http.get<PaymentsResponse>(
      `${this.baseUrl}/payments/order/${orderId}`,
    );
  }
}
