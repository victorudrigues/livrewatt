import { Role } from './session.service';

export type MigrationAction = 'validate' | 'sign-contract' | 'activate' | 'reject' | 'cancel';

export interface ActionInfo {
  action: MigrationAction;
  label: string;
  needsReason: boolean;
  destructive: boolean;
}

export const ACTIONS: Record<MigrationAction, ActionInfo> = {
  validate: { action: 'validate', label: 'Registrar validação da distribuidora', needsReason: false, destructive: false },
  'sign-contract': { action: 'sign-contract', label: 'Registrar CCV assinado', needsReason: false, destructive: false },
  activate: { action: 'activate', label: 'Ativar migração', needsReason: false, destructive: false },
  reject: { action: 'reject', label: 'Rejeitar pedido', needsReason: true, destructive: true },
  cancel: { action: 'cancel', label: 'Cancelar pedido', needsReason: true, destructive: true },
};

// Espelho da máquina de estados do domínio (MigrationStatus). Serve só para esconder
// botões inúteis; o servidor continua recusando transição inválida com 400.
const TRANSITIONS: Record<number, MigrationAction[]> = {
  1: ['validate', 'reject', 'cancel'],
  2: ['sign-contract', 'reject', 'cancel'],
  3: ['activate', 'cancel'],
};

// Mesma matriz das políticas do servidor (CanOperate / CanManage).
const REQUIRED: Record<MigrationAction, Role[]> = {
  validate: ['operador', 'gestor'],
  'sign-contract': ['operador', 'gestor'],
  activate: ['operador', 'gestor'],
  reject: ['gestor'],
  cancel: ['gestor'],
};

export function allowedActions(statusId: number, roles: readonly Role[]): ActionInfo[] {
  return (TRANSITIONS[statusId] ?? [])
    .filter(action => REQUIRED[action].some(role => roles.includes(role)))
    .map(action => ACTIONS[action]);
}

export function canCreateRequest(roles: readonly Role[]): boolean {
  return roles.includes('operador') || roles.includes('gestor');
}

export const STATUSES = [
  { id: 1, name: 'Solicitado' },
  { id: 2, name: 'Validado pela distribuidora' },
  { id: 3, name: 'CCV assinado' },
  { id: 4, name: 'Ativo' },
  { id: 5, name: 'Rejeitado' },
  { id: 6, name: 'Cancelado' },
] as const;
