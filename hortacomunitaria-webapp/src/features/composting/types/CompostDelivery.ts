import type { CompostOrigin } from "../../../types/enums"
import type { FactState } from "../../../types/records"
export interface CompostDelivery extends FactState {
  deliveredOn: string;
  massKg: number;
  origin: CompostOrigin;
  harvestId: string | null;
  dryingLotId: string | null;
  responsibleParticipantId: string | null;
  notes: string | null;
}
export interface CompostDeliveryValues {
  deliveredOn: string;
  massKg: number;
  origin: CompostOrigin;
  harvestId: string | null;
  dryingLotId: string | null;
  responsibleParticipantId: string | null;
  notes: string | null;
}
export const compostOrigins: readonly CompostOrigin[] = ['HarvestLoss', 'DryingDiscard', 'GardenResidue', 'Other']
