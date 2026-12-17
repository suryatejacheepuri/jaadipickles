export interface UserProfile {
  readonly id: string;
  readonly fullName: string;
  readonly email: string;
  readonly mobileNumber: string;
  readonly emailVerified: boolean;
  readonly roles: readonly string[];
}

export interface AuthResponse {
  readonly accessToken: string;
  readonly accessTokenExpiresAt: string;
  readonly user: UserProfile;
}

export interface RegisterRequest {
  readonly fullName: string;
  readonly email: string;
  readonly mobileNumber: string;
  readonly password: string;
  readonly confirmPassword: string;
}

export interface LoginRequest {
  readonly email: string;
  readonly password: string;
}

/** `unknown` until the first silent refresh attempt in the browser completes. */
export type SessionStatus = 'unknown' | 'authenticated' | 'anonymous';
