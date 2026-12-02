import { Router } from '@angular/router';

import {

  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  signal,

} from '@angular/core';

import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';

import {
  ProductQueryParams,
  ProductService,
  ProductSortField,
  SortDirection,
} from '../services/product.service';

import { AuthService } from '../services/auth.service';

import {
  CreateProductDto,
  Product,
  UpdateProductDto,
} from '../models/product.model';

@Component({
  selector: 'app-product-list',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
  ],
  templateUrl: './product-list.html',
  styleUrl: './product-list.css',
})
export class ProductList implements OnInit {
  private readonly productService = inject(ProductService);

  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);

  // Role-based permissions
  readonly canDeleteProducts = this.authService.canDeleteProducts;

  readonly products = signal<Product[]>([]);
  readonly totalCount = signal(0);
  readonly loading = signal(false);
  readonly submitting = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly editingId = signal<number | null>(null);

  readonly currentPage = signal(1);
  readonly pageSize = signal(10);
  readonly totalPages = signal(1);

  readonly searchName = signal('');
  readonly searchSku = signal('');

  readonly sortBy = signal<ProductSortField>('id');
  readonly sortOrder = signal<SortDirection>('desc');
  readonly currentUser = this.authService.currentUser;

  readonly profileInitials = computed(() => {
    const fullName = this.currentUser()?.fullName?.trim();

    if (!fullName) {
      return 'U';
    }

    return fullName
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part.charAt(0).toUpperCase())
      .join('');
  });

  readonly profileRole = computed(() => {
    return this.currentUser()?.role?.toUpperCase() ?? 'USER';
  });

  onLogout(): void {
    this.authService.logout();
    void this.router.navigateByUrl('/login');
  }

  // Dashboard summary values for the currently displayed page.
  readonly inStockCount = computed(
    () => this.products().filter((product) => product.quantity > 0).length
  );

  readonly outOfStockCount = computed(
    () => this.products().filter((product) => product.quantity === 0).length
  );

  readonly totalUnitsOnPage = computed(
    () => this.products().reduce(
      (total, product) => total + product.quantity,
      0
    )
  );

  readonly productForm = this.fb.nonNullable.group({
    name: [
      '',
      [
        Validators.required,
        Validators.minLength(2),
        Validators.maxLength(100),
      ],
    ],
    sku: [
      '',
      [
        Validators.required,
        Validators.minLength(3),
        Validators.maxLength(50),
      ],
    ],
    unitPrice: [
      0.01,
      [
        Validators.required,
        Validators.min(0.01),
      ],
    ],
    quantity: [
      0,
      [
        Validators.required,
        Validators.min(0),
      ],
    ],
  });

  ngOnInit(): void {
    this.loadProducts();
  }

  loadProducts(): void {
    this.loading.set(true);
    this.errorMessage.set(null);

    const query: ProductQueryParams = {
      page: this.currentPage(),
      pageSize: this.pageSize(),
      name: this.searchName(),
      sku: this.searchSku(),
      sortBy: this.sortBy(),
      sortOrder: this.sortOrder(),
    };

    this.productService
      .getProducts(query)
      .pipe(
        finalize(() => this.loading.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (res) => {
          this.products.set(res.items ?? []);
          this.totalCount.set(res.totalCount ?? 0);
          this.totalPages.set(Math.max(1, res.totalPages ?? 1));
        },
        error: (err: Error) => {
          this.errorMessage.set(err.message);
        },
      });
  }

  applySearchAndSort(
    name: string,
    sku: string,
    nextSortBy: string,
    nextSortOrder: string,
  ): void {
    const allowedFields: ProductSortField[] = [
      'id',
      'name',
      'sku',
      'unitprice',
      'quantity',
    ];

    const safeSortBy: ProductSortField =
      allowedFields.includes(nextSortBy as ProductSortField)
        ? nextSortBy as ProductSortField
        : 'id';

    const safeSortOrder: SortDirection =
      nextSortOrder === 'asc' ? 'asc' : 'desc';

    this.searchName.set(name.trim());
    this.searchSku.set(sku.trim());
    this.sortBy.set(safeSortBy);
    this.sortOrder.set(safeSortOrder);
    this.currentPage.set(1);

    this.loadProducts();
  }

  resetFilters(): void {
    this.searchName.set('');
    this.searchSku.set('');
    this.sortBy.set('id');
    this.sortOrder.set('desc');
    this.currentPage.set(1);

    this.loadProducts();
  }

  goToPage(page: number): void {
    const target = Math.min(
      this.totalPages(),
      Math.max(1, page)
    );

    if (target !== this.currentPage()) {
      this.currentPage.set(target);
      this.loadProducts();
    }
  }

  startEdit(product: Product): void {
    this.editingId.set(product.id);
    this.errorMessage.set(null);

    this.productForm.controls.unitPrice.setValidators([
      Validators.required,
      Validators.min(0),
    ]);

    this.productForm.controls.unitPrice.updateValueAndValidity();

    this.productForm.setValue({
      name: product.name,
      sku: product.sku,
      unitPrice: product.unitPrice,
      quantity: product.quantity,
    });

    window.scrollTo({
      top: 0,
      behavior: 'smooth',
    });
  }

  cancelEdit(): void {
    this.editingId.set(null);

    this.productForm.controls.unitPrice.setValidators([
      Validators.required,
      Validators.min(0.01),
    ]);

    this.productForm.controls.unitPrice.updateValueAndValidity();

    this.productForm.reset({
      name: '',
      sku: '',
      unitPrice: 0.01,
      quantity: 0,
    });
  }

  onSubmit(): void {
    if (this.productForm.invalid || this.submitting()) {
      this.productForm.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    const raw = this.productForm.getRawValue();
    const currentEditId = this.editingId();

    if (currentEditId !== null) {
      const updateDto: UpdateProductDto = {
        name: raw.name.trim(),
        sku: raw.sku.trim(),
        unitPrice: Number(raw.unitPrice),
        quantity: Math.max(0, Math.trunc(Number(raw.quantity))),
      };

      this.productService
        .updateProduct(currentEditId, updateDto)
        .pipe(
          finalize(() => this.submitting.set(false)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe({
          next: () => {
            this.cancelEdit();
            this.loadProducts();
          },
          error: (err: Error) => {
            this.errorMessage.set(err.message);
          },
        });
    } else {
      const createDto: CreateProductDto = {
        name: raw.name.trim(),
        sku: raw.sku.trim(),
        unitPrice: Number(raw.unitPrice),
        quantity: Math.max(0, Math.trunc(Number(raw.quantity))),
      };

      this.productService
        .createProduct(createDto)
        .pipe(
          finalize(() => this.submitting.set(false)),
          takeUntilDestroyed(this.destroyRef),
        )
        .subscribe({
          next: () => {
            this.productForm.reset({
              name: '',
              sku: '',
              unitPrice: 0.01,
              quantity: 0,
            });

            this.currentPage.set(1);
            this.sortBy.set('id');
            this.sortOrder.set('desc');

            this.loadProducts();
          },
          error: (err: Error) => {
            this.errorMessage.set(err.message);
          },
        });
    }
  }

  onQuantityChange(product: Product, delta: number): void {
    if (this.submitting()) {
      return;
    }

    const nextQuantity = Math.max(0, product.quantity + delta);

    if (nextQuantity === product.quantity) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    const updateDto: UpdateProductDto = {
      name: product.name,
      sku: product.sku,
      unitPrice: product.unitPrice,
      quantity: nextQuantity,
      categoryId: product.categoryId ?? null,
    };

    this.productService
      .updateProduct(product.id, updateDto)
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => this.loadProducts(),
        error: (err: Error) => {
          this.errorMessage.set(err.message);
        },
      });
  }

  onDeleteProduct(id: number): void {
    // Frontend permission guard
    if (!this.canDeleteProducts()) {
      return;
    }

    if (this.submitting()) {
      return;
    }

    const confirmed = window.confirm(
      'Are you sure you want to delete this product?'
    );

    if (!confirmed) {
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    this.productService
      .deleteProduct(id)
      .pipe(
        finalize(() => this.submitting.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: () => {
          if (this.editingId() === id) {
            this.cancelEdit();
          }

          this.loadProducts();
        },
        error: (err: Error) => {
          this.errorMessage.set(err.message);
        },
      });
  }

  trackByProductId(_index: number, product: Product): number {
    return product.id;
  }
}
