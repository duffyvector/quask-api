# Dynamic Query + Saved Views Frontend Specification

## Purpose

Define a generic Angular page pattern to list any registered backend entity with:
- dynamic columns
- generic search
- structured filters
- sorting and paging
- saved views (private/public, default view)

The backend already enforces entity-level permissions and field allowlists.

---

## API Contract

### `IDynamicQueryAppService`

- `getAll(input: DynamicQueryInput): DynamicQueryResult`
- `getEntitySchema(entityName: string): EntitySchemaDto`

### `IEntityViewAppService`

- `getViewsForEntity(entityName: string): EntityViewDto[]`
- `saveView(input: SaveEntityViewDto): EntityViewDto`
- `deleteView(input: EntityDto<Guid>): void`
- `setDefaultView(input: EntityDto<Guid>): void`

---

## TypeScript DTO Equivalents (NSwag generated)

```ts
export interface DynamicFilterClause {
  field: string;
  operator: 'eq' | 'contains' | 'gt' | 'lt' | 'in';
  value?: string;
  values?: string[];
}

export interface DynamicQueryInput {
  entityName: string;
  fields: string[];
  filter?: string; // generic search bar
  filters: DynamicFilterClause[]; // structured clauses
  sorting?: string;
  skipCount: number;
  maxResultCount: number;
}

export interface DynamicQueryResult {
  totalCount: number;
  items: { [key: string]: any }[];
}

export interface EntityFieldDto {
  name: string;
  displayName: string;
  dataType: 'string' | 'boolean' | 'datetime' | 'guid' | 'number';
  isFilterable: boolean;
  isSortable: boolean;
  isSearchable: boolean;
}

export interface EntitySchemaDto {
  entityName: string;
  fields: EntityFieldDto[];
}

export interface EntityViewDto {
  id: string;
  entityName: string;
  name: string;
  isDefault: boolean;
  isPublic: boolean;
  columnsJson?: string;
  filtersJson?: string;
  sorting?: string;
  userId?: number;
  creatorUserId?: number;
}

export interface SaveEntityViewDto {
  id?: string;
  entityName: string;
  name: string;
  isDefault: boolean;
  isPublic: boolean;
  columnsJson?: string;
  filtersJson?: string;
  sorting?: string;
}
```

---

## Filter vs Filters (Important)

### `filter` (generic search)
Single search string from the top search bar.
Server expands it to OR `contains` across all fields where `isSearchable = true`.

### `filters` (structured)
Detailed filter rows from filter builder.
Each clause is ANDed together and ANDed with generic `filter`.

Example combined behavior:
- `filter = "acme"` searches all searchable fields for `acme`
- `filters = [{ field: 'isActive', operator: 'eq', value: 'true' }]`
- final result: generic search AND `isActive = true`

---

## Generic Entity List Page Pattern

Route:
- `/:entityName/list`
- optional query param: `?viewId=<guid>`

Component:
- `EntityListComponent` (generic)
- input: `entityName`

Responsibilities:
1. Load schema (`getEntitySchema`) and cache per entity.
2. Load available views (`getViewsForEntity`).
3. Resolve active view:
   - `viewId` from URL if present
   - else user's default view
   - else first available view / fallback
4. Build query payload from:
   - selected columns
   - generic search text
   - structured filter rows
   - sorting
   - paging
5. Execute `getAll` and render table.

---

## UI Components

### 1) View Switcher
- Shows public + user private views.
- Highlights active view.
- `+ New View` button.
- Keeps `viewId` in URL.

### 2) Column Manager
- Source: `schema.fields`
- controls:
  - show/hide
  - drag/drop reorder
- persist in `columnsJson`.

### 3) Filter Builder
- rows: field + operator + value
- only `isFilterable=true` fields selectable
- operator choices by `dataType`:
  - string: `eq`, `contains`, `in`
  - number: `eq`, `gt`, `lt`, `in`
  - boolean: `eq`
  - datetime: `eq`, `gt`, `lt`, `in`
  - guid: `eq`, `in`
- value control by `dataType`:
  - string => text input
  - number => number input
  - boolean => toggle/select
  - datetime => date picker
  - guid => text/lookup

### 4) Search Bar
- bound to `DynamicQueryInput.filter`
- UI hint: list searchable fields from `schema.fields.filter(f => f.isSearchable)`

### 5) Save View Dialog
- name
- public/private toggle
- set as default checkbox
- saves `columnsJson`, `filtersJson`, `sorting`

---

## NSwag Integration Notes

All DTO contracts above are generated from `swagger.json`.

`DynamicQueryResult.items` is dynamic (`{[key:string]: any}`), so use a cast at the feature boundary:

```ts
const rows = result.items as Partial<ExportJobDto>[];
```

Use existing entity DTOs (`ExportJobDto`, `ConnectionDto`, etc.) as cast targets.

---

## State Flow

1. App load
2. `getEntitySchema(entityName)`
3. `getViewsForEntity(entityName)`
4. apply URL/default view
5. build query from columns + filter + filters + sort + page
6. `getAll(query)`
7. render table
8. user updates search/filters/columns -> repeat steps 5-7

---

## ExportJob Walkthrough

Entity: `ExportJob`

Example searchable fields:
- `name`
- `query`
- `schedule`

Example query payload:

```json
{
  "entityName": "ExportJob",
  "fields": ["id", "name", "schedule", "isActive", "lastExecutionTime"],
  "filter": "daily",
  "filters": [
	{ "field": "isActive", "operator": "eq", "value": "true" },
	{ "field": "startDate", "operator": "gt", "value": "2026-01-01" }
  ],
  "sorting": "name asc",
  "skipCount": 0,
  "maxResultCount": 25
}
```

Example Angular service usage:

```ts
getExportJobsList(input: DynamicQueryInput): Observable<{ totalCount: number; items: Partial<ExportJobDto>[] }> {
  return this.dynamicQueryClient.getAll(input).pipe(
	map(r => ({
	  totalCount: r.totalCount,
	  items: r.items as Partial<ExportJobDto>[]
	}))
  );
}
```

---

## Public vs Private Views Rules

- Public views are visible to all users in a tenant.
- Private views are visible only to owner.
- Only owner can edit/delete their own view.
- Any user can choose a public view as their active/default view on the UI.

---

## Recommended Angular Implementation Structure

- `dynamic-query.service.ts` (API wrapper)
- `entity-view.service.ts` (saved views API wrapper)
- `entity-schema.store.ts` (cache schema metadata by entity)
- `entity-list.component.ts` (generic list shell)
- `view-switcher.component.ts`
- `column-manager.component.ts`
- `filter-builder.component.ts`
- feature wrappers per entity (thin):
  - `export-job-list-page.component.ts` => passes `entityName='ExportJob'`
  - `connection-list-page.component.ts` => passes `entityName='Connection'`
