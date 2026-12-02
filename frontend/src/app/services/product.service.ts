
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpParams } from '@angular/common/http';
import { catchError, Observable, throwError } from 'rxjs';

import { environment } from '../../environments/environment';
import { Product, ProductListResponse, UpdateProductDto, CreateProductDto } from '../models/product.model';

export type ProductSortField = 'id' | 'name' | 'sku' | 'unitprice' | 'quantity';
export type SortDirection = 'asc' | 'desc';

export interface ProductQueryParams {
  page?: number;
  pageSize?: number;
  name?: string;
  sku?: string;
  sortBy?: 'id' | 'name' | 'sku' | 'unitprice' | 'quantity';
  sortOrder?: 'asc' | 'desc';
}

@Injectable({
  providedIn: 'root',
})
export class ProductService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${environment.apiBaseUrl}/api/products`;


  getProducts(query: ProductQueryParams = {}): Observable<ProductListResponse> {
  const safePage = Math.max(1, Math.trunc(query.page ?? 1));
  const safePageSize = Math.min(100, Math.max(1, Math.trunc(query.pageSize ?? 10)));
  const safeSortBy = query.sortBy ?? 'id';
  const safeSortOrder = query.sortOrder === 'asc' ? 'asc' : 'desc';

  let params = new HttpParams()
    .set('page', String(safePage))
    .set('pageSize', String(safePageSize))
    .set('sortBy', safeSortBy)
    .set('sortOrder', safeSortOrder);

  const cleanName = query.name?.trim();
  const cleanSku = query.sku?.trim();

  if (cleanName) {
    params = params.set('name', cleanName);
  }

  if (cleanSku) {
    params = params.set('sku', cleanSku);
  }

  return this.http
    .get<ProductListResponse>(this.baseUrl, { params })
    .pipe(catchError((err) => this.mapHttpError(err)));

  }
  getProductById (id: number) : Observable<Product>{
   if(!this.isValidId(id)){
    return throwError(() => new Error("Invalid product ID."));
   }
   return this.http
      .get<Product>(`${this.baseUrl}/${id}`)
      .pipe(catchError((err) => this.mapHttpError(err)));

  }
   createProduct(dto: CreateProductDto): Observable<Product>{
    const payload: CreateProductDto ={
      name: dto.name.trim(),
      sku: dto.sku.trim(),
      unitPrice: Number(dto.unitPrice),
      quantity: Math.max(0, Math.trunc(Number(dto.quantity))),
      categoryId: dto.categoryId ?? null,
   };
   return this.http
   .post<Product>(this.baseUrl , payload)
   .pipe(catchError((err)=> this.mapHttpError(err)));
  }


  updateProduct(id: number, dto: UpdateProductDto): Observable<void> {
    if (!this.isValidId(id)) {
      return throwError(() => new Error('Invalid product ID.'));
    }

    const payload: UpdateProductDto = {
      name: dto.name.trim(),
      sku: dto.sku.trim(),
      unitPrice: Number(dto.unitPrice),
      quantity: Math.max(0, Math.trunc(Number(dto.quantity))),
      categoryId: dto.categoryId ?? null,
    };
    return this.http
      .put<void>(`${this.baseUrl}/${id}`, payload)
      .pipe(catchError((err) => this.mapHttpError(err)));
  }
  deleteProduct(id: number): Observable<void> {
    if (!this.isValidId(id)) {
      return throwError(() => new Error('Invalid product ID.'));
    }
    return this.http
      .delete<void>(`${this.baseUrl}/${id}`)
      .pipe(catchError((err) => this.mapHttpError(err)));
  }
  private isValidId(id: number): boolean{
    return Number.isInteger(id) && id > 0;
}

private mapHttpError(error: HttpErrorResponse): Observable<never> {
    let message = 'Unexpected error occurred while communicating with the API.';

    if (error.status === 0) {
      message = 'Cannot reach backend API. Check server status, base URL, or CORS.';
    } else if (error.status === 400) {
      message = 'Invalid input data. Check required fields and validation rules.';
    } else if (error.status === 404) {
      message = 'Product not found.';
    } else if (error.status === 409) {
      message = 'Conflict error (for example, duplicate SKU).';
    } else if (error.status >= 500) {
      message = 'Server error occurred. Please try again later.';
    }

    return throwError(() => new Error(message));
  }

}
