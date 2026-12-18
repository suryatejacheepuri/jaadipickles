import { HttpClient } from '@angular/common/http';
import { inject, Injectable, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { firstValueFrom } from 'rxjs';
import { API_BASE_URL, CSRF_HEADER } from '../api/api';
import {
  Address,
  CheckoutPreview,
  CheckoutSession,
  PaymentStatus,
  UpsertAddress,
} from './checkout.models';

@Injectable({ providedIn: 'root' })
export class CheckoutService {
  private readonly http = inject(HttpClient);
  private readonly api = inject(API_BASE_URL);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  private options() {
    return {
      withCredentials: true,
      headers: { [CSRF_HEADER.name]: CSRF_HEADER.value },
    };
  }

  preview(): Promise<CheckoutPreview> {
    return firstValueFrom(this.http.get<CheckoutPreview>(`${this.api}/checkout/preview`, this.options()));
  }

  placeOrder(params: {
    addressId: string | null;
    newAddress: UpsertAddress | null;
    saveNewAddress: boolean;
    cartRowVersion: string;
    customerNote?: string;
    idempotencyKey: string;
  }): Promise<CheckoutSession> {
    const address = params.addressId
      ? { addressId: params.addressId, newAddress: null, saveNewAddress: false }
      : { addressId: null, newAddress: params.newAddress, saveNewAddress: params.saveNewAddress };
    return firstValueFrom(
      this.http.post<CheckoutSession>(
        `${this.api}/checkout/orders`,
        {
          address,
          idempotencyKey: params.idempotencyKey,
          customerNote: params.customerNote ?? null,
          cartRowVersion: params.cartRowVersion,
        },
        this.options(),
      ),
    );
  }

  retryPayment(orderId: string): Promise<CheckoutSession> {
    return firstValueFrom(
      this.http.post<CheckoutSession>(`${this.api}/checkout/orders/${orderId}/retry-payment`, {}, this.options()),
    );
  }

  paymentStatus(orderId: string): Promise<PaymentStatus> {
    return firstValueFrom(
      this.http.get<PaymentStatus>(`${this.api}/checkout/orders/${orderId}/payment-status`, this.options()),
    );
  }

  verifyPayment(orderId: string, razorpayPaymentId: string, razorpayOrderId: string, razorpaySignature: string): Promise<PaymentStatus> {
    return firstValueFrom(
      this.http.post<PaymentStatus>(
        `${this.api}/payments/verify`,
        { orderId, razorpayPaymentId, razorpayOrderId, razorpaySignature },
        this.options(),
      ),
    );
  }

  completeSimulatedPayment(orderId: string): Promise<PaymentStatus> {
    return firstValueFrom(
      this.http.post<PaymentStatus>(`${this.api}/payments/orders/${orderId}/complete-simulated`, {}, this.options()),
    );
  }

  listAddresses(): Promise<Address[]> {
    return firstValueFrom(this.http.get<Address[]>(`${this.api}/account/addresses`, this.options()));
  }

  saveAddress(body: UpsertAddress): Promise<Address> {
    return firstValueFrom(this.http.post<Address>(`${this.api}/account/addresses`, body, this.options()));
  }

  async openRazorpayCheckout(session: CheckoutSession): Promise<{ paymentId: string; orderId: string; signature: string }> {
    if (!this.isBrowser) {
      throw new Error('Razorpay checkout requires a browser.');
    }

    await this.loadRazorpayScript();
    const RazorpayCtor = (window as unknown as { Razorpay: new (o: unknown) => { open(): void; on(e: string, h: (r: unknown) => void): void } })
      .Razorpay;

    return new Promise((resolve, reject) => {
      const rzp = new RazorpayCtor({
        key: session.razorpayKeyId,
        amount: session.amountPaise,
        currency: session.currency,
        name: 'Jaadi Pickles',
        description: `Order ${session.orderNumber}`,
        order_id: session.razorpayOrderId,
        prefill: {
          name: session.customerName,
          email: session.customerEmail,
          contact: session.customerMobile.replace(/^\+91/, ''),
        },
        theme: { color: '#1b3a2a' },
        handler: (response: { razorpay_payment_id: string; razorpay_order_id: string; razorpay_signature: string }) => {
          resolve({
            paymentId: response.razorpay_payment_id,
            orderId: response.razorpay_order_id,
            signature: response.razorpay_signature,
          });
        },
        modal: {
          ondismiss: () => reject(new Error('Payment cancelled')),
        },
      });
      rzp.on('payment.failed', (response: unknown) => {
        const err = response as { error?: { description?: string } };
        reject(new Error(err.error?.description ?? 'Payment failed'));
      });
      rzp.open();
    });
  }

  private loadRazorpayScript(): Promise<void> {
    if (!this.isBrowser) {
      return Promise.resolve();
    }

    if ((window as unknown as { Razorpay?: unknown }).Razorpay) {
      return Promise.resolve();
    }

    return new Promise((resolve, reject) => {
      const script = document.createElement('script');
      script.src = 'https://checkout.razorpay.com/v1/checkout.js';
      script.async = true;
      script.onload = () => resolve();
      script.onerror = () => reject(new Error('Could not load Razorpay checkout.'));
      document.body.appendChild(script);
    });
  }
}