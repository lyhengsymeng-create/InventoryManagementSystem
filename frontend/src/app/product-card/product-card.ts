
import { Component, inject, input, output } from '@angular/core';

import { Product } from '../models/product.model';
import { AuthService } from '../services/auth.service';

@Component({
  selector: 'app-product-card',
  imports: [],
  styleUrl: './product-card.css',
  templateUrl: './product-card.html',
})
export class ProductCard {
  private readonly authService = inject(AuthService);

  public readonly product = input.required<Product>();

  public readonly quantityChange = output<number>();
  public readonly deleteProduct = output<number>();
  public readonly editProduct = output<Product>();

  // Only ADMIN and MANAGER can see and use Delete.
  public readonly canDeleteProducts =
    this.authService.canDeleteProducts;

  protected onIncrease(): void {
    this.quantityChange.emit(1);
  }

  protected onDecrease(): void {
    this.quantityChange.emit(-1);
  }

  protected onDelete(): void {
    if (!this.canDeleteProducts()) {
      return;
    }

    this.deleteProduct.emit(this.product().id);
  }

  protected onEdit(): void {
    this.editProduct.emit(this.product());
  }
}
