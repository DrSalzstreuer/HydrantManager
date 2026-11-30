import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest';
import { FilterOperator, ListSortDirection } from '@core/api';
import { HttpClient } from '@core/http';
import { HydrantsApiController, hydrantsApi } from './hydrantsApi';
import type { HydrantDetail, HydrantMapPoint } from '../models/hydrantModels';

const mockServer = setupServer();

beforeAll(() => mockServer.listen());
afterEach(() => mockServer.resetHandlers());
afterAll(() => mockServer.close());

const sampleDetail: HydrantDetail = {
  id: 'hyd-1',
  number: 'H-101',
  type: 1,
  status: 1,
  latitude: 52.52,
  longitude: 13.405,
  nominalDiameterMm: 100,
  flowRateLitersPerMin: 1600,
  street: 'Lindenweg 4',
  locationHint: 'Vor dem Tor',
  notes: null,
  lastInspectedAtUtc: null,
  createdAtUtc: '2026-01-01T00:00:00Z',
  updatedAtUtc: null,
  rowVersion: 'AAAAAAAAB9E='
};

describe('HydrantsApiController', () => {
  it('ruft Kartenpunkte unter /api/hydrants/map-points mit optionalem Status-Filter ab', async () => {
    let capturedQuery = '';
    mockServer.use(
      http.get('http://localhost/api/hydrants/map-points', ({ request }) => {
        capturedQuery = new URL(request.url).search;
        const points: HydrantMapPoint[] = [
          {
            id: 'hyd-1',
            number: 'H-101',
            type: 1,
            status: 2,
            latitude: 52.52,
            longitude: 13.405,
            street: 'Lindenweg 4',
            locationHint: null,
            assignedToCurrentUserToday: true
          }
        ];
        return HttpResponse.json(points);
      })
    );

    const pointsWithoutStatus = await hydrantsApi.getMapPoints(true);
    expect(pointsWithoutStatus).toHaveLength(1);
    expect(capturedQuery).toBe('?onlyMineToday=true');

    await hydrantsApi.getMapPoints(false, 2);
    expect(capturedQuery).toBe('?onlyMineToday=false&status=2');
  });

  it('unterstuetzt getById, create, update (PUT), patch (RFC 7396), remove und queryGrid', async () => {
    let capturedPatchContentType: string | null = null;
    let capturedIfMatch: string | null = null;
    let capturedDeleteIfMatch: string | null = null;

    mockServer.use(
      http.get('http://localhost/api/hydrants/hyd-1', () => HttpResponse.json(sampleDetail)),
      http.post('http://localhost/api/hydrants', () =>
        HttpResponse.json(sampleDetail, { status: 201 })
      ),
      http.put('http://localhost/api/hydrants/hyd-1', ({ request }) => {
        capturedIfMatch = request.headers.get('If-Match');
        return HttpResponse.json({ ...sampleDetail, status: 2 });
      }),
      http.patch('http://localhost/api/hydrants/hyd-1', async ({ request }) => {
        capturedPatchContentType = request.headers.get('Content-Type');
        capturedIfMatch = request.headers.get('If-Match');
        const body = (await request.json()) as Record<string, unknown>;
        return HttpResponse.json({ ...sampleDetail, ...body });
      }),
      http.delete('http://localhost/api/hydrants/hyd-1', ({ request }) => {
        capturedDeleteIfMatch = request.headers.get('If-Match');
        return new HttpResponse(null, { status: 204 });
      }),
      http.post('http://localhost/api/hydrants/grid', () =>
        HttpResponse.json({ data: [sampleDetail], total: 1 })
      )
    );

    const controller = new HydrantsApiController('/api/hydrants', new HttpClient());
    const fetched = await controller.getById('hyd-1');
    expect(fetched.number).toBe('H-101');

    const created = await controller.create({
      number: 'H-101',
      type: 1,
      status: 1,
      latitude: 52.52,
      longitude: 13.405,
      nominalDiameterMm: 100,
      flowRateLitersPerMin: 1600,
      street: 'Lindenweg 4',
      locationHint: 'Vor dem Tor',
      notes: null
    });
    expect(created.id).toBe('hyd-1');

    const updated = await controller.update('hyd-1', {
      ...created,
      status: 2,
      expectedRowVersion: 'AAAAAAAAB9E='
    });
    expect(updated.status).toBe(2);
    expect(capturedIfMatch).toBe('"AAAAAAAAB9E="');

    const patched = await controller.patch(
      'hyd-1',
      { street: null, notes: undefined, status: 3 },
      'AAAAAAAAB9E='
    );
    expect(patched.street).toBeNull();
    expect(patched.status).toBe(3);
    expect(capturedPatchContentType).toContain('application/merge-patch+json');

    await controller.remove('hyd-1', 'AAAAAAAAB9E=');
    expect(capturedDeleteIfMatch).toBe('"AAAAAAAAB9E="');

    const grid = await controller.queryGrid({
      page: 1,
      pageSize: 10,
      sorts: [{ member: 'Number', sortDirection: ListSortDirection.Ascending }],
      filters: [{ member: 'Status', operator: FilterOperator.IsEqualTo, value: 1 }]
    });
    expect(grid.total).toBe(1);
    expect(grid.data[0].id).toBe('hyd-1');
  });
});
