import { Injectable } from '@angular/core';
import { BehaviorSubject, Observable } from 'rxjs';

/**
 * Service for managing dashboard parameters with local storage persistence.
 * Session parameters (sessionStorage) take precedence over saved defaults (localStorage).
 * 
 * Priority order (highest to lowest):
 * 1. sessionStorage (session-specific overrides)
 * 2. localStorage (user's saved defaults)
 * 3. Component defaults
 */
@Injectable({
  providedIn: 'root'
})
export class DashboardParameterService {
  private readonly STORAGE_KEY = 'dashboard_params';
  private readonly SESSION_PREFIX = 'session_';
  private readonly CUSTOM_PARAMS_PREFIX = 'custom_';

  private parametersSubject = new BehaviorSubject<DashboardParameters>({});
  public parameters$: Observable<DashboardParameters> = this.parametersSubject.asObservable();

  constructor() {
    this.loadParameters();
  }

  /**
   * Load parameters from storage with proper precedence
   * Session parameters override defaults
   */
  private loadParameters(): void {
    const stored = this.getStoredParameters();
    const session = this.getSessionParameters();

    // Session variables take precedence
    const merged = { ...stored, ...session };
    this.parametersSubject.next(merged);
  }

  /**
   * Get parameters stored in localStorage (user defaults)
   */
  private getStoredParameters(): DashboardParameters {
    try {
      const stored = localStorage.getItem(this.STORAGE_KEY);
      return stored ? JSON.parse(stored) : {};
    } catch (error) {
      console.warn('Failed to parse stored parameters:', error);
      return {};
    }
  }

  /**
   * Get parameters from sessionStorage (session-specific overrides)
   */
  private getSessionParameters(): DashboardParameters {
    try {
      const session = sessionStorage.getItem(this.SESSION_PREFIX + this.STORAGE_KEY);
      return session ? JSON.parse(session) : {};
    } catch (error) {
      console.warn('Failed to parse session parameters:', error);
      return {};
    }
  }

  /**
   * Get all current parameters (session + defaults)
   */
  getParameters(): DashboardParameters {
    return this.parametersSubject.value;
  }

  /**
   * Get a specific parameter with fallback to default
   */
  getParameter(key: string, defaultValue?: any): any {
    const current = this.parametersSubject.value;
    return current[key] !== undefined ? current[key] : defaultValue;
  }

  /**
   * Set a parameter value locally
   * @param key Parameter key
   * @param value Parameter value
   * @param isSessionOnly If true, saves to sessionStorage (session-only, takes precedence).
   *                     If false, saves to localStorage (persistent, user default)
   */
  setParameter(key: string, value: any, isSessionOnly: boolean = false): void {
    const current = this.parametersSubject.value;
    current[key] = value;
    this.parametersSubject.next(current);

    if (isSessionOnly) {
      // Save to sessionStorage (session-only, takes precedence)
      const sessionParams = this.getSessionParameters();
      sessionParams[key] = value;
      sessionStorage.setItem(
        this.SESSION_PREFIX + this.STORAGE_KEY,
        JSON.stringify(sessionParams)
      );
    } else {
      // Save to localStorage (persistent default)
      const stored = this.getStoredParameters();
      stored[key] = value;
      localStorage.setItem(this.STORAGE_KEY, JSON.stringify(stored));
    }
  }

  /**
   * Set multiple parameters at once
   */
  setParameters(params: DashboardParameters, isSessionOnly: boolean = false): void {
    const current = this.parametersSubject.value;
    const merged = { ...current, ...params };
    this.parametersSubject.next(merged);

    if (isSessionOnly) {
      const sessionParams = this.getSessionParameters();
      Object.assign(sessionParams, params);
      sessionStorage.setItem(
        this.SESSION_PREFIX + this.STORAGE_KEY,
        JSON.stringify(sessionParams)
      );
    } else {
      const stored = this.getStoredParameters();
      Object.assign(stored, params);
      localStorage.setItem(this.STORAGE_KEY, JSON.stringify(stored));
    }
  }

  /**
   * Override parameters for this session only
   * These take precedence over stored defaults
   */
  setSessionParameters(params: DashboardParameters): void {
    this.setParameters(params, true);
  }

  /**
   * Set custom/dynamic parameters
   * @param params Key-value pairs of custom parameters
   * @param isSessionOnly Session-only or persistent
   */
  setCustomParameters(params: { [key: string]: string }, isSessionOnly: boolean = false): void {
    const customParams = this.getParameter('customParams', {}) || {};
    Object.assign(customParams, params);
    this.setParameter('customParams', customParams, isSessionOnly);
  }

  /**
   * Get custom/dynamic parameters as a JSON string (for API calls)
   */
  getCustomParametersAsJson(): string {
    const customParams = this.getParameter('customParams', {});
    return customParams && Object.keys(customParams).length > 0
      ? JSON.stringify(customParams)
      : null;
  }

  /**
   * Clear session overrides (revert to defaults)
   */
  clearSessionParameters(): void {
    sessionStorage.removeItem(this.SESSION_PREFIX + this.STORAGE_KEY);
    this.loadParameters();
  }

  /**
   * Clear all stored parameters
   */
  clearAllParameters(): void {
    localStorage.removeItem(this.STORAGE_KEY);
    sessionStorage.removeItem(this.SESSION_PREFIX + this.STORAGE_KEY);
    this.parametersSubject.next({});
  }

  /**
   * Export current parameters for sharing/bookmarking
   * Returns Base64 encoded JSON string
   */
  exportParameters(): string {
    const params = this.parametersSubject.value;
    return btoa(JSON.stringify(params));
  }

  /**
   * Import parameters from shared/bookmarked state
   * @param encoded Base64 encoded JSON string
   * @param isSessionOnly If true, imports as session-only (takes precedence)
   */
  importParameters(encoded: string, isSessionOnly: boolean = true): boolean {
    try {
      const params = JSON.parse(atob(encoded));
      this.setParameters(params, isSessionOnly);
      return true;
    } catch (error) {
      console.error('Failed to import parameters:', error);
      return false;
    }
  }

  /**
   * Get parameters formatted for API call
   */
  getApiInputParameters(): any {
    const params = this.parametersSubject.value;
    return {
      month: params['month'],
      year: params['year'],
      dataDate: params['dataDate'] ? new Date(params['dataDate']).toISOString() : null,
      startDate: params['startDate'] ? new Date(params['startDate']).toISOString() : null,
      endDate: params['endDate'] ? new Date(params['endDate']).toISOString() : null,
      dynamicParameterValues: this.getCustomParametersAsJson()
    };
  }
}

export interface DashboardParameters {
  [key: string]: any;
  month?: number;
  year?: number;
  dataDate?: Date | string;
  startDate?: Date | string;
  endDate?: Date | string;
  customParams?: { [key: string]: string };
}
