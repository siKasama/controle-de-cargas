import type { Status } from '../api';
import { rotuloStatus } from '../formato';

export function SeloStatus({ status }: { status: Status }) {
  return <span className={`selo selo-${status}`}>{rotuloStatus[status]}</span>;
}
