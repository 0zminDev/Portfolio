export interface AuthSession {
  authenticated: boolean;
  login: string | null;
  avatarUrl: string | null;
}
