export interface AssignedRouteStop {
  stopId: string;
  hydrantId: string;
  hydrantNumber: string;
  street: string | null;
  latitude: number;
  longitude: number;
  sortOrder: number;
  status: number;
}

export interface AssignedRoute {
  id: string;
  name: string;
  scheduledDate: string;
  status: number;
  notes: string | null;
  totalStops: number;
  completedStops: number;
  stops: AssignedRouteStop[];
}
