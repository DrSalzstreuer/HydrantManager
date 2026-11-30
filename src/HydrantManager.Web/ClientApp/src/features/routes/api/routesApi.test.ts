import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest';
import { routesApi } from './routesApi';
import type { AssignedRoute } from '../models/routeModels';

const mockServer = setupServer();

beforeAll(() => mockServer.listen());
afterEach(() => mockServer.resetHandlers());
afterAll(() => mockServer.close());

describe('RoutesApiController', () => {
  it('laedt die Tagesrouten des angemeldeten Benutzers von /api/routes/my-today', async () => {
    const sampleRoutes: AssignedRoute[] = [
      {
        id: 'route-1',
        name: 'Nordbezirk Fruehschicht',
        scheduledDate: '2026-11-30',
        status: 1,
        notes: null,
        totalStops: 2,
        completedStops: 1,
        stops: []
      }
    ];

    mockServer.use(
      http.get('http://localhost/api/routes/my-today', () => HttpResponse.json(sampleRoutes))
    );

    const routes = await routesApi.getMyToday();

    expect(routes).toHaveLength(1);
    expect(routes[0].name).toBe('Nordbezirk Fruehschicht');
  });
});
