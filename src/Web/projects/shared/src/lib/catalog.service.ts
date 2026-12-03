import { Inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { API_BASE_URL } from './api-config';
import { Product } from './models';

export interface ProductsResponse {
  products: Product[];
}

export interface ProductResponse {
  product: Product;
}

export interface CreateProductRequest {
  name: string;
  category: string[];
  description: string;
  imageFile: string;
  price: number;
}

export interface UpdateProductRequest extends CreateProductRequest {
  id: string;
}

@Injectable({ providedIn: 'root' })
export class CatalogService {
  constructor(
    private readonly http: HttpClient,
    @Inject(API_BASE_URL) private readonly baseUrl: string,
  ) {}

  getProducts(pageNumber = 1, pageSize = 100): Observable<ProductsResponse> {
    return this.http.get<ProductsResponse>(
      `${this.baseUrl}/catalog/products?pageNumber=${pageNumber}&pageSize=${pageSize}`,
    );
  }

  getProduct(id: string): Observable<ProductResponse> {
    return this.http.get<ProductResponse>(
      `${this.baseUrl}/catalog/products/${id}`,
    );
  }

  getByCategory(category: string): Observable<ProductsResponse> {
    return this.http.get<ProductsResponse>(
      `${this.baseUrl}/catalog/products/category/${encodeURIComponent(category)}`,
    );
  }

  createProduct(request: CreateProductRequest): Observable<{ id: string }> {
    return this.http.post<{ id: string }>(
      `${this.baseUrl}/catalog/products`,
      request,
    );
  }

  updateProduct(request: UpdateProductRequest): Observable<{ isSuccess: boolean }> {
    return this.http.put<{ isSuccess: boolean }>(
      `${this.baseUrl}/catalog/products`,
      request,
    );
  }

  deleteProduct(id: string): Observable<{ isSuccess: boolean }> {
    return this.http.delete<{ isSuccess: boolean }>(
      `${this.baseUrl}/catalog/products/${id}`,
    );
  }
}
