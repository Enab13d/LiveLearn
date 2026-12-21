import { Order } from '../model/order';

// Ordering's page of orders: the orders themselves already match the model.
export interface OrderPageDto {
  items: Order[];
  currentPage: number;
  pageSize: number;
  totalCount: number;
}
