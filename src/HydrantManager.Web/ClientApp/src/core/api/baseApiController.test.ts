import { http, HttpResponse } from 'msw';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, describe, expect, it } from 'vitest';
import { ApiError, HttpClient } from '@core/http';
import {
  BaseApiController,
  createMergePatch,
  FilterCompositionLogicalOperator,
  FilterOperator,
  ListSortDirection,
  stripUndefinedFields,
  type DataSourceRequest,
  type DataSourceResult
} from './index';

interface SampleHydrant {
  id: string;
  number: string;
  street: string | null;
  notes: string | null;
  status: number;
  rowVersion: string;
}

class SampleHydrantsController extends BaseApiController {
  public constructor(client: HttpClient) {
    super('/api/v1/hydrants', client);
  }

  public fetchById(id: string): Promise<SampleHydrant> {
    return this.get<SampleHydrant>(this.buildPath(id));
  }

  public createItem(payload: { number: string }): Promise<SampleHydrant> {
    return this.post<SampleHydrant>('', payload);
  }

  public replaceItem(id: string, payload: SampleHydrant): Promise<SampleHydrant> {
    return this.put<SampleHydrant>(id, payload, this.withIfMatch(payload.rowVersion));
  }

  public patchItem(
    id: string,
    patch: Record<string, unknown>,
    rowVersion?: string
  ): Promise<SampleHydrant> {
    return this.patchMerge<SampleHydrant>(id, patch, { expectedRowVersion: rowVersion });
  }

  public deleteItem(id: string, rowVersion?: string): Promise<void> {
    return this.delete<void>(id, { expectedRowVersion: rowVersion });
  }

  public searchGrid(
    request: DataSourceRequest,
    method: 'POST' | 'GET' = 'POST'
  ): Promise<DataSourceResult<SampleHydrant>> {
    return this.queryDataSource<SampleHydrant>('grid', request, { method });
  }
}

const mockServer = setupServer();

beforeAll(() => mockServer.listen());
afterEach(() => mockServer.resetHandlers());
afterAll(() => mockServer.close());

describe('BaseApiController, RFC-7396 PATCH und Telerik DataSource', () => {
  it('berechnet minimale RFC-7396-Merge-Patches unter Beibehaltung expliziter null-Werte', () => {
    const base: {
      number: string;
      street: string | null;
      notes: string | null;
      status: number;
    } = {
      number: 'H-01',
      street: 'Hauptstrasse 1',
      notes: 'Alt',
      status: 1
    };

    const patch = createMergePatch(base, {
      number: 'H-01',
      street: null,
      notes: undefined,
      status: 2
    });

    expect(patch).toEqual({
      street: null,
      status: 2
    });
    expect('number' in patch).toBe(false);
    expect('notes' in patch).toBe(false);
  });

  it('sendet PATCH mit application/merge-patch+json, If-Match und ohne undefined-Felder', async () => {
    let capturedContentType: string | null = null;
    let capturedIfMatch: string | null = null;
    let capturedBodyText = '';

    mockServer.use(
      http.patch('http://localhost/api/v1/hydrants/hyd-1', async ({ request }) => {
        capturedContentType = request.headers.get('Content-Type');
        capturedIfMatch = request.headers.get('If-Match');
        capturedBodyText = await request.text();
        return HttpResponse.json({
          id: 'hyd-1',
          number: 'H-01',
          street: null,
          notes: 'Unveraendert',
          status: 2,
          rowVersion: 'AAAAAAAAB9F='
        });
      })
    );

    const controller = new SampleHydrantsController(new HttpClient());
    const result = await controller.patchItem(
      'hyd-1',
      { street: null, notes: undefined, status: 2 },
      'AAAAAAAAB9E='
    );

    expect(result.status).toBe(2);
    expect(capturedContentType).toContain('application/merge-patch+json');
    expect(capturedIfMatch).toBe('"AAAAAAAAB9E="');
    expect(JSON.parse(capturedBodyText)).toEqual({ street: null, status: 2 });
  });

  it('fuehrt CRUD-Endpunkte mit sauberem Pfad-Encoding und If-Match aus', async () => {
    let capturedPutIfMatch: string | null = null;
    let capturedDeleteIfMatch: string | null = null;

    mockServer.use(
      http.get('http://localhost/api/v1/hydrants/hyd%2F1', () =>
        HttpResponse.json({
          id: 'hyd/1',
          number: 'H-1',
          street: 'Ring',
          notes: null,
          status: 1,
          rowVersion: 'RV1'
        })
      ),
      http.post('http://localhost/api/v1/hydrants', () =>
        HttpResponse.json(
          {
            id: 'hyd-2',
            number: 'H-2',
            street: null,
            notes: null,
            status: 1,
            rowVersion: 'RV2'
          },
          { status: 201 }
        )
      ),
      http.put('http://localhost/api/v1/hydrants/hyd-2', ({ request }) => {
        capturedPutIfMatch = request.headers.get('If-Match');
        return HttpResponse.json({
          id: 'hyd-2',
          number: 'H-2-neu',
          street: null,
          notes: null,
          status: 1,
          rowVersion: 'RV3'
        });
      }),
      http.delete('http://localhost/api/v1/hydrants/hyd-2', ({ request }) => {
        capturedDeleteIfMatch = request.headers.get('If-Match');
        return new HttpResponse(null, { status: 204 });
      })
    );

    const controller = new SampleHydrantsController(new HttpClient());
    const fetched = await controller.fetchById('hyd/1');
    const created = await controller.createItem({ number: 'H-2' });
    const replaced = await controller.replaceItem('hyd-2', created);
    await controller.deleteItem('hyd-2', '"RV3"');

    expect(fetched.number).toBe('H-1');
    expect(created.id).toBe('hyd-2');
    expect(replaced.number).toBe('H-2-neu');
    expect(capturedPutIfMatch).toBe('"RV2"');
    expect(capturedDeleteIfMatch).toBe('"RV3"');
  });

  it('uebertraegt Telerik DataSourceRequest exakt und prueft DataSourceResult-Fehler', async () => {
    let capturedBody: DataSourceRequest | null = null;
    let capturedGetQuery = '';

    mockServer.use(
      http.post('http://localhost/api/v1/hydrants/grid', async ({ request }) => {
        capturedBody = (await request.json()) as DataSourceRequest;
        return HttpResponse.json({
          data: [
            {
              id: 'hyd-1',
              number: 'H-01',
              street: 'Marktplatz',
              notes: null,
              status: 1,
              rowVersion: 'RV1'
            }
          ],
          total: 1
        });
      }),
      http.get('http://localhost/api/v1/hydrants/grid', ({ request }) => {
        capturedGetQuery = new URL(request.url).search;
        return HttpResponse.json({
          data: [],
          total: 0,
          errors: 'Ungueltiger Sortierfeldname'
        });
      })
    );

    const controller = new SampleHydrantsController(new HttpClient());
    const dataSourceRequest: DataSourceRequest = {
      page: 1,
      pageSize: 25,
      sorts: [{ member: 'Number', sortDirection: ListSortDirection.Ascending }],
      filters: [
        {
          logicalOperator: FilterCompositionLogicalOperator.And,
          filterDescriptors: [
            {
              member: 'Number',
              operator: FilterOperator.Contains,
              value: 'H-'
            }
          ]
        }
      ]
    };

    const result = await controller.searchGrid(dataSourceRequest, 'POST');
    expect(result.total).toBe(1);
    expect(result.data[0].number).toBe('H-01');
    expect(capturedBody).toEqual(dataSourceRequest);

    await expect(controller.searchGrid({ page: 2, pageSize: 10 }, 'GET')).rejects.toBeInstanceOf(
      ApiError
    );
    expect(capturedGetQuery).toContain('page=2');
    expect(capturedGetQuery).toContain('pageSize=10');
  });

  it('vergleicht Date-Zeitstempel und verschachtelte Array-Objekte mit undefined-Keys korrekt', () => {
    const identicalDatePatch = createMergePatch(
      { at: new Date('2026-01-01T00:00:00.000Z') },
      { at: new Date('2026-01-01T00:00:00.000Z') }
    );
    expect(identicalDatePatch).toEqual({});

    const changedDate = new Date('2026-01-02T00:00:00.000Z');
    const changedDatePatch = createMergePatch(
      { at: new Date('2026-01-01T00:00:00.000Z') },
      { at: changedDate }
    );
    expect(changedDatePatch).toEqual({ at: changedDate });

    const arrayUndefinedPatch = createMergePatch(
      { items: [{ label: 'A' }] },
      { items: [{ label: 'A', note: undefined }] as Array<{ label: string; note?: string }> }
    );
    expect(arrayUndefinedPatch).toEqual({});

    const arrayNullPatch = createMergePatch(
      {
        items: [{ label: 'A', note: undefined }] as Array<{ label: string; note?: string | null }>
      },
      { items: [{ label: 'A', note: null }] }
    );
    expect(arrayNullPatch).toEqual({ items: [{ label: 'A', note: null }] });

    const cleaned = stripUndefinedFields({
      list: [
        { code: 'H-1', note: undefined },
        { code: 'H-2', deletedAt: null }
      ]
    });
    const cleanedList = cleaned.list as Array<Record<string, unknown>>;
    expect(cleanedList).toEqual([{ code: 'H-1' }, { code: 'H-2', deletedAt: null }]);
    expect('note' in cleanedList[0]).toBe(false);
    expect('deletedAt' in cleanedList[1]).toBe(true);
    expect(cleanedList[1].deletedAt).toBeNull();
  });
});
