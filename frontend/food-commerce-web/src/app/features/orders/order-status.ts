/** Human-readable labels for API enum names returned on orders. */
export function formatOrderStatus(value: string): string {
  return value.replace(/([a-z])([A-Z])/g, '$1 $2');
}

export function orderStatusTone(status: string): 'neutral' | 'success' | 'warning' | 'danger' {
  switch (status) {
    case 'Delivered':
    case 'Confirmed':
      return 'success';
    case 'Cancelled':
    case 'PaymentFailed':
    case 'Returned':
      return 'danger';
    case 'PendingPayment':
    case 'Processing':
    case 'Packed':
    case 'Shipped':
    case 'OutForDelivery':
      return 'warning';
    default:
      return 'neutral';
  }
}