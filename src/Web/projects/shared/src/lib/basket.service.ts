import { Inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_BASE_URL } from './api-config';
import {
  BasketCheckoutDto,
  CheckoutResponse,
  ShoppingCart,
} from './models';

export interface BasketResponse {
  cart: ShoppingCart;
}

export interface StoreBasketResponse {
  userName: string;
}

@Injectable({ providedIn: 'root' })
export class BasketService {
  constructor(
    private readonly http: HttpClient,
    @Inject(API_BASE_URL) private readonly baseUrl: string,
  ) {}

  getBasket(): Observable<BasketResponse> {
    return this.http.get<BasketResponse>(`${this.baseUrl}/basket`);
  }

  storeBasket(cart: ShoppingCart): Observable<StoreBasketResponse> {
    return this.http.post<StoreBasketResponse>(`${this.baseUrl}/basket`, { cart });
  }

  deleteBasket(): Observable<{ isSuccess: boolean }> {
    return this.http.delete<{ isSuccess: boolean }>(`${this.baseUrl}/basket`);
  }

  checkout(details: BasketCheckoutDto): Observable<CheckoutResponse> {
    return this.http.post<CheckoutResponse>(`${this.baseUrl}/basket/checkout`, {
      basketCheckoutDto: details,
    });
  }
}
