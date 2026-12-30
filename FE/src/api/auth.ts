import { request, setAccessToken } from './client'
import { getDeviceGuid } from './deviceGuid'
import type { ExecutionRes, ResultRes } from './types'

/** `LoginRes` / `RefreshTokenRes` */
export interface AuthTokens {
  token: string
  permissions: string[]
}

/** Error codes of AuthControllerMS the UI branches on. */
export const AuthErrorCodes = {
  invalidCredential: 'Auth.Login.InvalidCredential',
  willBeLockedOut: 'Auth.Login.WillBeLockedOut',
  lockedOut: 'Auth.Login.LockedOut',
  passwordChangeRequired: 'Auth.Login.PasswordChangeRequired',
} as const

export async function login(username: string, password: string): Promise<AuthTokens> {
  const response = await request<ResultRes<AuthTokens>>('/auth/login', {
    method: 'POST',
    body: { deviceGuid: getDeviceGuid(), username, password },
  })

  const tokens = response.result!
  setAccessToken(tokens.token)
  return tokens
}

export async function logout(): Promise<void> {
  try {
    await request<ExecutionRes>('/auth/logout', { method: 'POST', body: { deviceGuid: getDeviceGuid() } })
  } finally {
    setAccessToken(null)
  }
}

export function changeRequiredPassword(userName: string, currentPassword: string, newPassword: string): Promise<ExecutionRes> {
  return request<ExecutionRes>('/auth/password/change-required', {
    method: 'POST',
    body: { userName, currentPassword, newPassword },
  })
}
