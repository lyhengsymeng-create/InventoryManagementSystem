// src/app/models/product.model.ts
export interface Product {
  id: number;
  name: string;
  sku: string;
  unitPrice: number;
  quantity: number;
  categoryId?: number | null;
}

export interface ProductListResponse {
  items: Product[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}
export interface CreateProductDto {
  name: string;
  sku: string;
  unitPrice: number;
  quantity: number;
  categoryId?: number | null;
}

export interface UpdateProductDto {
  name: string;
  sku: string;
  unitPrice: number;
  quantity: number;
  categoryId?: number | null;
}
