export const ROLE_EMPLOYEE = 'Employee'
export const ROLE_ACCOUNTANT = 'Accountant'
export const ROLE_OWNER = 'SystemOwner'

export const MANAGER_ROLES = [ROLE_ACCOUNTANT, ROLE_OWNER]

export function homeForRole(role: string): string {
  return role === ROLE_EMPLOYEE ? '/min-ferie' : '/overblik'
}
