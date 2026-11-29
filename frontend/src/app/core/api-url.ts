import { environment } from '../../environments/environment';

export function isOwnApiUrl(url: string): boolean {
  return url.startsWith(environment.apiUrl);
}
