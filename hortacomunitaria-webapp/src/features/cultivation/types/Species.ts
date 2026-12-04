import type { CatalogState } from "../../../types/records"
import type { VisualGrowthValues } from './VisualGrowth'
export interface Species extends CatalogState, VisualGrowthValues {
  imageUrl: string | null;
  commonName: string;
  scientificName: string | null;
  description: string | null;
  /** Marcação da pessoa autenticada; vem só na listagem, onde as favoritas aparecem primeiro. */
  isFavorite?: boolean;
}
export interface SpeciesValues {
  commonName: string;
  scientificName: string | null;
  description: string | null;
}
