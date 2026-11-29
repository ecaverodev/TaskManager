export interface User {
  id:       string;
  email:    string;
  fullName: string;
}

export interface AuthResponse {
  accessToken:  string;
  expiresAtUtc: string;
  user:         User;
}

export interface LoginRequest {
  email:    string;
  password: string;
}

export interface RegisterRequest extends LoginRequest {
  fullName: string;
}
