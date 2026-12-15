import { CurrencyPipe } from '@angular/common';
import { inject, LOCALE_ID, Pipe, PipeTransform } from '@angular/core';

// A course price in USD; 0 is a free course.
@Pipe({ name: 'coursePrice' })
export class CoursePricePipe implements PipeTransform {
  private readonly currency = new CurrencyPipe(inject(LOCALE_ID));

  transform(price: number): string {
    return price === 0 ? 'Free' : (this.currency.transform(price, 'USD') ?? '');
  }
}
