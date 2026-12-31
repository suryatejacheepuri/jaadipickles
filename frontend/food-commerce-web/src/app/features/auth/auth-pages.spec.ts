import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { Type } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap, provideRouter, Router } from '@angular/router';
import { LoginPage } from './login.page';
import { SignupPage } from './signup.page';

function setup<T>(component: Type<T>, query: Record<string, string> = {}) {
  TestBed.configureTestingModule({
    imports: [component],
    providers: [
      provideRouter([]),
      provideHttpClient(),
      provideHttpClientTesting(),
      { provide: ActivatedRoute, useValue: { snapshot: { queryParamMap: convertToParamMap(query) } } },
    ],
  });
  const fixture = TestBed.createComponent(component);
  fixture.detectChanges();
  return { fixture, backend: TestBed.inject(HttpTestingController), el: fixture.nativeElement as HTMLElement };
}

function type(el: HTMLElement, selector: string, value: string) {
  const input = el.querySelector<HTMLInputElement>(selector)!;
  input.value = value;
  input.dispatchEvent(new Event('input'));
}

async function submit(fixture: ComponentFixture<unknown>) {
  (fixture.nativeElement as HTMLElement).querySelector('form')!.dispatchEvent(new Event('submit'));
  fixture.detectChanges();
  await fixture.whenStable();
}

const authResponse = {
  accessToken: 't',
  accessTokenExpiresAt: new Date(Date.now() + 900_000).toISOString(),
  user: { id: '1', fullName: 'Asha Rao', email: 'asha@example.com', mobileNumber: '+919876543210', emailVerified: false, roles: ['Customer'] },
};

describe('LoginPage', () => {
  it('shows inline errors and sends nothing when the form is empty', async () => {
    const { fixture, backend, el } = setup(LoginPage);
    await submit(fixture);

    expect(el.textContent).toContain('Email or mobile is required.');
    expect(el.textContent).toContain('Password is required.');
    expect(el.querySelector('input[autocomplete=username]')?.getAttribute('aria-invalid')).toBe('true');
    backend.expectNone('/api/v1/auth/login');
  });

  it('moves focus to the first invalid field', async () => {
    const { fixture, el } = setup(LoginPage);
    document.body.appendChild(el);
    await submit(fixture);
    await fixture.whenStable();

    expect(document.activeElement).toBe(el.querySelector('input[autocomplete=username]'));
    el.remove();
  });

  it('signs in and returns to a safe return URL', async () => {
    const { fixture, backend, el } = setup(LoginPage, { returnUrl: '/account' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    type(el, 'input[autocomplete=username]', ' asha@example.com ');
    type(el, 'input[autocomplete=current-password]', 'Mango&Chilli42');
    await submit(fixture);

    const req = backend.expectOne('/api/v1/auth/login');
    expect(req.request.body).toEqual({ email: 'asha@example.com', password: 'Mango&Chilli42' });
    req.flush(authResponse);
    expect(navigate).toHaveBeenCalledWith('/account');
  });

  it('ignores external return URLs', async () => {
    const { fixture, backend, el } = setup(LoginPage, { returnUrl: '//evil.example' });
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    type(el, 'input[autocomplete=username]', 'asha@example.com');
    type(el, 'input[autocomplete=current-password]', 'Mango&Chilli42');
    await submit(fixture);
    backend.expectOne('/api/v1/auth/login').flush(authResponse);
    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('accepts a mobile number as the sign-in identifier', async () => {
    const { fixture, backend, el } = setup(LoginPage);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    type(el, 'input[autocomplete=username]', '9876543210');
    type(el, 'input[autocomplete=current-password]', 'Mango&Chilli42');
    await submit(fixture);

    const req = backend.expectOne('/api/v1/auth/login');
    expect(req.request.body).toEqual({ email: '9876543210', password: 'Mango&Chilli42' });
    req.flush(authResponse);
    expect(navigate).toHaveBeenCalledWith('/');
  });

  it('shows the generic server message and clears the password on failure', async () => {
    const { fixture, backend, el } = setup(LoginPage);
    type(el, 'input[autocomplete=username]', 'asha@example.com');
    type(el, 'input[autocomplete=current-password]', 'wrong-password');
    await submit(fixture);

    backend
      .expectOne('/api/v1/auth/login')
      .flush({ title: 'The email or password is incorrect.', status: 401, code: 'auth.invalid_credentials' }, { status: 401, statusText: 'Unauthorized' });
    fixture.detectChanges();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('The email or password is incorrect.');
    expect(el.querySelector<HTMLInputElement>('input[autocomplete=current-password]')?.value).toBe('');
  });

  it('explains an expired session', () => {
    const { el } = setup(LoginPage, { reason: 'session-expired' });
    expect(el.textContent).toContain('Your session has ended');
  });
});

describe('SignupPage', () => {
  async function fillValid(fixture: ComponentFixture<unknown>, el: HTMLElement) {
    type(el, 'input[autocomplete=name]', 'Asha Rao');
    type(el, 'input[type=email]', 'asha@example.com');
    type(el, 'input[type=tel]', '98765 43210');
    const passwords = el.querySelectorAll<HTMLInputElement>('input[autocomplete=new-password]');
    passwords[0].value = 'Mango&Chilli42';
    passwords[0].dispatchEvent(new Event('input'));
    passwords[1].value = 'Mango&Chilli42';
    passwords[1].dispatchEvent(new Event('input'));
    await submit(fixture);
  }

  it('validates every field before calling the API', async () => {
    const { fixture, backend, el } = setup(SignupPage);
    type(el, 'input[type=tel]', '12345');
    await submit(fixture);

    expect(el.textContent).toContain('Full name is required.');
    expect(el.textContent).toContain('Enter a valid 10-digit Indian mobile number.');
    backend.expectNone('/api/v1/auth/register');
  });

  it('registers with a normalised mobile number and shows the welcome state', async () => {
    const { fixture, backend, el } = setup(SignupPage);
    await fillValid(fixture, el);

    const req = backend.expectOne('/api/v1/auth/register');
    expect(req.request.body).toEqual({
      fullName: 'Asha Rao',
      email: 'asha@example.com',
      mobileNumber: '9876543210',
      password: 'Mango&Chilli42',
      confirmPassword: 'Mango&Chilli42',
    });
    req.flush(authResponse, { status: 201, statusText: 'Created' });
    fixture.detectChanges();

    expect(el.textContent).toContain('Welcome to Jaadi, Asha.');
  });

  it('maps server field errors onto the matching inputs', async () => {
    const { fixture, backend, el } = setup(SignupPage);
    await fillValid(fixture, el);

    backend.expectOne('/api/v1/auth/register').flush(
      { title: 'Validation failed', status: 409, code: 'auth.email_taken', errors: { email: ['An account with this email already exists.'] } },
      { status: 409, statusText: 'Conflict' },
    );
    fixture.detectChanges();

    expect(el.textContent).toContain('An account with this email already exists.');
    expect(el.querySelector('input[type=email]')?.getAttribute('aria-invalid')).toBe('true');
  });
});
