import { Component, OnInit, OnDestroy } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { SafeHtml } from '@angular/platform-browser';
import { Subject } from 'rxjs';
import { takeUntil, debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { DashboardParameterService, DashboardParameters } from './services/dashboard-parameter.service';
import { HandlebarsRenderService } from './services/handlebars-render.service';
import {
  DashboardsServiceProxy,
  PanelPromptsServiceProxy,
  GetDashboardWithDetailsOutput,
  PanelWithPromptsDto,
  PanelPromptDataResultDto,
  GetPanelPrompDataInputDto
} from '@shared/service-proxies/service-proxies';
import { NotifyService } from 'abp';

@Component({
  selector: 'app-dashboard-view',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.css']
})
export class DashboardViewComponent implements OnInit, OnDestroy {
  dashboardId: string;
  dashboard: any;
  panels: PanelWithPromptsDto[] = [];
  loading = true;
  loadingPanels = new Set<string>();

  // Parameter state
  month: number;
  year: number;
  dataDate: Date;
  startDate: Date;
  endDate: Date;
  customParameters: { [key: string]: string } = {};
  dashboardDynamicParams: any[] = [];

  // Subjects for parameter changes with debouncing
  private parameterChange$ = new Subject<{ key: string; value: any; isSessionOnly: boolean }>();
  private destroy$ = new Subject<void>();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private dashboardService: DashboardsServiceProxy,
    private panelService: PanelPromptsServiceProxy,
    private parameterService: DashboardParameterService,
    private handlebarsService: HandlebarsRenderService,
    private notify: NotifyService
  ) {
    this.setupParameterChangeHandler();
  }

  ngOnInit(): void {
    // Get dashboard ID from route
    this.dashboardId = this.route.snapshot.params['id'];

    // Check for shared state in URL
    const sharedState = this.route.snapshot.queryParams['state'];
    if (sharedState) {
      this.parameterService.importParameters(sharedState, true);
    }

    // Load saved parameters (session > defaults)
    this.loadSavedParameters();

    // Subscribe to parameter changes
    this.parameterService.parameters$
      .pipe(takeUntil(this.destroy$))
      .subscribe(() => {
        this.loadSavedParameters();
        this.refreshPanelData();
      });

    // Initial load
    this.loadDashboard();
  }

  /**
   * Load parameters from service (session takes precedence)
   */
  private loadSavedParameters(): void {
    const params = this.parameterService.getParameters();

    // Load standard parameters with defaults
    const now = new Date();
    this.month = params['month'] ?? now.getMonth() + 1;
    this.year = params['year'] ?? now.getFullYear();
    this.dataDate = params['dataDate'] ? new Date(params['dataDate']) : null;
    this.startDate = params['startDate'] ? new Date(params['startDate']) : null;
    this.endDate = params['endDate'] ? new Date(params['endDate']) : null;
    this.customParameters = params['customParams'] ?? {};
  }

  /**
   * Load dashboard with all panels and prompts
   */
  private loadDashboard(): void {
    this.loading = true;
    this.dashboardService.getDashboardWithDetails({ id: this.dashboardId })
      .subscribe(
        (result: GetDashboardWithDetailsOutput) => {
          this.dashboard = result.dashboard;
          this.panels = result.panels || [];

          // Extract dynamic parameter definitions from dashboard
          if (this.dashboard.dynamicParameter) {
            try {
              this.dashboardDynamicParams = JSON.parse(this.dashboard.dynamicParameter);
            } catch {
              this.dashboardDynamicParams = [];
            }
          }

          this.loading = false;

          // Now load data for each panel with current parameters
          this.refreshPanelData();
        },
        error => {
          this.loading = false;
          this.notify.error('Failed to load dashboard');
          console.error('Failed to load dashboard:', error);
        }
      );
  }

  /**
   * Refresh panel data using current parameters
   */
  private refreshPanelData(): void {
    for (const panel of this.panels) {
      if (panel.panel && panel.panel.id) {
        this.loadPanelData(panel);
      }
    }
  }

  /**
   * Load data for a specific panel
   */
  private loadPanelData(panel: PanelWithPromptsDto): void {
    const panelId = panel.panel.id;
    this.loadingPanels.add(panelId);

    const input = this.buildPanelDataInput(panelId);

    this.panelService.getPanelDataAsync(input)
      .subscribe(
        (data: PanelPromptDataResultDto[]) => {
          panel.panelData = data;
          this.loadingPanels.delete(panelId);
        },
        error => {
          console.error(`Failed to load panel ${panelId} data:`, error);
          this.loadingPanels.delete(panelId);
          this.notify.warn(`Failed to load data for panel`);
        }
      );
  }

  /**
   * Build input DTO with current parameters
   */
  private buildPanelDataInput(panelId: string): GetPanelPrompDataInputDto {
    return {
      panelId,
      month: this.month,
      year: this.year,
      dataDate: this.dataDate,
      startDate: this.startDate,
      endDate: this.endDate,
      dynamicParameterValues: JSON.stringify(this.customParameters)
    };
  }

  /**
   * Setup debounced parameter change handler
   */
  private setupParameterChangeHandler(): void {
    this.parameterChange$
      .pipe(
        debounceTime(500), // Wait 500ms after last change
        distinctUntilChanged((prev, curr) => JSON.stringify(prev) === JSON.stringify(curr)),
        takeUntil(this.destroy$)
      )
      .subscribe(({ key, value, isSessionOnly }) => {
        this.parameterService.setParameter(key, value, isSessionOnly);
      });
  }

  /**
   * Called when user changes a standard parameter (persistent)
   */
  onParameterChange(paramName: string, value: any): void {
    switch (paramName) {
      case 'month':
        this.month = value;
        break;
      case 'year':
        this.year = value;
        break;
      case 'dataDate':
        this.dataDate = value;
        break;
      case 'startDate':
        this.startDate = value;
        break;
      case 'endDate':
        this.endDate = value;
        break;
      default:
        return;
    }

    // Emit debounced change (persistent by default)
    this.parameterChange$.next({
      key: paramName,
      value: value,
      isSessionOnly: false
    });
  }

  /**
   * Called for session-specific parameter override
   */
  onSessionParameterChange(paramName: string, value: any): void {
    this.onParameterChange(paramName, value);

    // Emit as session-only (takes precedence)
    this.parameterChange$.next({
      key: paramName,
      value: value,
      isSessionOnly: true
    });
  }

  /**
   * Called when user changes a custom/dynamic parameter
   */
  onCustomParameterChange(paramName: string, value: string, isSessionOnly: boolean = false): void {
    this.customParameters[paramName] = value;
    this.parameterService.setCustomParameters({ [paramName]: value }, isSessionOnly);
    
    // Refresh panels with new custom parameter
    this.refreshPanelData();
  }

  /**
   * Clear all session overrides and revert to saved defaults
   */
  resetToDefaults(): void {
    this.parameterService.clearSessionParameters();
    this.loadSavedParameters();
    this.refreshPanelData();
    this.notify.success('Reset to default parameters');
  }

  /**
   * Save current parameters as new defaults
   */
  saveAsDefaults(): void {
    const params: DashboardParameters = {
      month: this.month,
      year: this.year,
      dataDate: this.dataDate,
      startDate: this.startDate,
      endDate: this.endDate,
      customParams: this.customParameters
    };
    this.parameterService.setParameters(params, false);
    this.notify.success('Parameters saved as defaults');
  }

  /**
   * Generate shareable URL with current parameters
   */
  shareCurrentState(): void {
    const encoded = this.parameterService.exportParameters();
    const url = `${window.location.href.split('?')[0]}?state=${encoded}`;
    navigator.clipboard.writeText(url).then(() => {
      this.notify.success('Shareable link copied to clipboard');
    }).catch(() => {
      this.notify.warn('Failed to copy link. You can share this URL manually');
      console.log('Shareable URL:', url);
    });
  }

  /**
   * Check if there are unsaved session changes
   */
  hasSessionChanges(): boolean {
    const session = sessionStorage.getItem('session_' + 'dashboard_params');
    return session !== null && session.length > 0;
  }

  /**
   * Get label for a dynamic parameter
   */
  getDynamicParameterLabel(sqlParam: string): string {
    const def = this.dashboardDynamicParams.find(p =>
      p.sqlParameter?.toLowerCase() === sqlParam.toLowerCase()
    );
    return def?.displayName || sqlParam;
  }

  /**
   * Get type for a dynamic parameter
   */
  getDynamicParameterType(sqlParam: string): string {
    const def = this.dashboardDynamicParams.find(p =>
      p.sqlParameter?.toLowerCase() === sqlParam.toLowerCase()
    );
    return def?.type || 'string';
  }

  /**
   * Check if panel is currently loading
   */
  isPanelLoading(panelId: string): boolean {
    return this.loadingPanels.has(panelId);
  }

  /**
   * Render Handlebars template with panel data
   */
  renderHandlebarsTemplate(template: string, panelData: PanelPromptDataResultDto[]): SafeHtml {
    if (!template) {
      return this.handlebarsService.renderSafe('', {});
    }

    const data = this.handlebarsService.preparePanelData(panelData);
    return this.handlebarsService.renderSafe(template, data);
  }

  /**
   * Get year options for dropdown
   */
  getYearOptions(): number[] {
    const currentYear = new Date().getFullYear();
    return Array.from({ length: 10 }, (_, i) => currentYear - 5 + i);
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }
}
