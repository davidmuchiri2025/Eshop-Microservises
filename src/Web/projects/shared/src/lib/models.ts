export interface Product {
  id: string;
  name: string;
  category: string[];
  description: string;
  imageFile: string;
  price: number;
}

export interface CartItem {
  quantity: number;
  color: string;
  price: number;
  productId: string;
  productName: string;
}

export interface ShoppingCart {
  userName: string;
  items: CartItem[];
  totalPrice: number;
}

export interface AuthTokenResult {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
  roles: string[];
}

export interface LoginResponse {
  token: AuthTokenResult;
  displayName: string;
  roles: string[];
}

export interface RegisterResponse {
  token: AuthTokenResult;
}

export interface RefreshResponse {
  token: AuthTokenResult;
}

export interface MeResponse {
  userId: string;
  email: string | null;
  displayName: string;
  roles: string[];
}

export interface BasketCheckoutDto {
  userName: string;
  customerId: string;
  firstName: string;
  lastName: string;
  emailAddress: string;
  phoneNumber: string;
  addressLine: string;
  city: string;
  county: string;
  country: string;
  postalCode?: string | null;
  paymentMethod: number;
}

export interface CheckoutResponse {
  isSuccess: boolean;
  orderId: string | null;
}

export interface AddressDto {
  firstName: string;
  lastName: string;
  emailAddress?: string | null;
  phoneNumber: string;
  addressLine: string;
  city: string;
  county: string;
  country: string;
  postalCode?: string | null;
}

export interface PaymentDto {
  paymentMethod: number;
  amount: number;
  currency: string;
  status: number;
  providerReference?: string | null;
}

export interface OrderItemDto {
  orderId: string;
  productId: string;
  quantity: number;
  price: number;
}

export interface OrderDto {
  id: string;
  customerId: string;
  orderName: string;
  shippingAddress: AddressDto;
  billingAddress: AddressDto;
  payment: PaymentDto;
  status: number;
  orderItems: OrderItemDto[];
}

export interface PaymentResponse {
  id: string;
  orderId: string;
  provider: string;
  amount: number;
  currency: string;
  status: string;
  phoneNumber?: string | null;
  providerReference?: string | null;
  receiptNumber?: string | null;
  failureReason?: string | null;
  createdAtUtc: string;
  updatedAtUtc: string;
  completedAtUtc?: string | null;
}

export interface InitiateMpesaPaymentResponse {
  paymentId: string;
  status: string;
  customerMessage: string;
  providerReference?: string | null;
}

export interface PaginatedOrders {
  pageIndex: number;
  pageSize: number;
  count: number;
  data: OrderDto[];
}

export const ORDER_STATUS = {
  AwaitingPayment: 0,
  Paid: 1,
  Processing: 2,
  Packed: 3,
  Shipped: 4,
  Delivered: 5,
  Cancelled: 6,
  PaymentFailed: 7,
  Refunded: 8,
  Returned: 9,
} as const;

export const PAYMENT_METHOD = {
  Mpesa: 1,
  Card: 2,
  PayPal: 3,
} as const;

export const PAYMENT_STATUS = {
  Pending: 0,
  Paid: 1,
  Failed: 2,
  Refunded: 3,
} as const;

export function orderStatusLabel(status: number): string {
  switch (status) {
    case ORDER_STATUS.AwaitingPayment:
      return 'Awaiting payment';
    case ORDER_STATUS.Paid:
      return 'Paid';
    case ORDER_STATUS.Processing:
      return 'Processing';
    case ORDER_STATUS.Packed:
      return 'Packed';
    case ORDER_STATUS.Shipped:
      return 'Shipped';
    case ORDER_STATUS.Delivered:
      return 'Delivered';
    case ORDER_STATUS.Cancelled:
      return 'Cancelled';
    case ORDER_STATUS.PaymentFailed:
      return 'Payment failed';
    case ORDER_STATUS.Refunded:
      return 'Refunded';
    case ORDER_STATUS.Returned:
      return 'Returned';
    default:
      return 'Unknown';
  }
}

export const ORDER_STATUS_OPTIONS = [
  { value: ORDER_STATUS.AwaitingPayment, label: 'Awaiting payment' },
  { value: ORDER_STATUS.Paid, label: 'Paid' },
  { value: ORDER_STATUS.Processing, label: 'Processing' },
  { value: ORDER_STATUS.Packed, label: 'Packed' },
  { value: ORDER_STATUS.Shipped, label: 'Shipped' },
  { value: ORDER_STATUS.Delivered, label: 'Delivered' },
  { value: ORDER_STATUS.Cancelled, label: 'Cancelled' },
  { value: ORDER_STATUS.PaymentFailed, label: 'Payment failed' },
  { value: ORDER_STATUS.Refunded, label: 'Refunded' },
  { value: ORDER_STATUS.Returned, label: 'Returned' },
];

export function paymentMethodLabel(method: number): string {
  switch (method) {
    case PAYMENT_METHOD.Mpesa:
      return 'M-Pesa';
    case PAYMENT_METHOD.Card:
      return 'Card';
    case PAYMENT_METHOD.PayPal:
      return 'PayPal';
    default:
      return 'Unknown';
  }
}

export function paymentStatusLabel(status: number): string {
  switch (status) {
    case PAYMENT_STATUS.Pending:
      return 'Pending';
    case PAYMENT_STATUS.Paid:
      return 'Paid';
    case PAYMENT_STATUS.Failed:
      return 'Failed';
    case PAYMENT_STATUS.Refunded:
      return 'Refunded';
    default:
      return 'Unknown';
  }
}

export function formatKes(value: number): string {
  return new Intl.NumberFormat('en-KE', {
    style: 'currency',
    currency: 'KES',
    maximumFractionDigits: 0,
  }).format(value);
}

export const KENYA_COUNTIES = [
  'Baringo', 'Bomet', 'Bungoma', 'Busia', 'Elgeyo-Marakwet', 'Embu', 'Garissa',
  'Homa Bay', 'Isiolo', 'Kajiado', 'Kakamega', 'Kericho', 'Kiambu', 'Kilifi',
  'Kirinyaga', 'Kisii', 'Kisumu', 'Kitui', 'Kwale', 'Laikipia', 'Lamu', 'Machakos',
  'Makueni', 'Mandera', 'Marsabit', 'Meru', 'Migori', 'Mombasa', 'Murang\'a',
  'Nairobi', 'Nakuru', 'Nandi', 'Narok', 'Nyamira', 'Nyandarua', 'Nyeri', 'Samburu',
  'Siaya', 'Taita-Taveta', 'Tana River', 'Tharaka-Nithi', 'Trans Nzoia', 'Turkana',
  'Uasin Gishu', 'Vihiga', 'Wajir', 'West Pokot',
];
