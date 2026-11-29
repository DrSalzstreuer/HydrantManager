export type InspectionStatus = 1 | 2 | 3 | 4;

export interface InspectionSummary {
  id: string;
  hydrantId: string;
  hydrantNumber: string;
  status: InspectionStatus;
  resultingHydrantStatus: number | null;
  startedAtUtc: string;
  completedAtUtc: string | null;
  submittedToAuthorityAtUtc: string | null;
  answerCount: number;
  photoCount: number;
}
