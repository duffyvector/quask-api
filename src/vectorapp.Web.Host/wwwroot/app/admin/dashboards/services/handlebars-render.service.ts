import { Injectable } from '@angular/core';
import { DomSanitizer, SafeHtml } from '@angular/platform-browser';
import * as Handlebars from 'handlebars';

/**
 * Service for rendering Handlebars templates with panel data
 */
@Injectable({
  providedIn: 'root'
})
export class HandlebarsRenderService {
  constructor(private sanitizer: DomSanitizer) {
    this.registerCustomHelpers();
  }

  /**
   * Register custom Handlebars helpers for use in templates
   */
  private registerCustomHelpers(): void {
    // Currency formatter
    Handlebars.registerHelper('currency', (value: number, currency: string = 'USD') => {
      if (typeof value !== 'number') return value;
      return new Intl.NumberFormat('en-US', {
        style: 'currency',
        currency: currency
      }).format(value);
    });

    // Number formatter
    Handlebars.registerHelper('number', (value: number, decimals: number = 0) => {
      if (typeof value !== 'number') return value;
      return value.toFixed(decimals);
    });

    // Date formatter
    Handlebars.registerHelper('formatDate', (date: any, format: string = 'MM/dd/yyyy') => {
      if (!date) return '';
      const d = new Date(date);
      // Simple date formatting
      return d.toLocaleDateString('en-US', {
        year: 'numeric',
        month: '2-digit',
        day: '2-digit'
      });
    });

    // Percentage formatter
    Handlebars.registerHelper('percentage', (value: number, decimals: number = 2) => {
      if (typeof value !== 'number') return value;
      return (value * 100).toFixed(decimals) + '%';
    });

    // Math operations
    Handlebars.registerHelper('add', (a: number, b: number) => {
      return (Number(a) || 0) + (Number(b) || 0);
    });

    Handlebars.registerHelper('subtract', (a: number, b: number) => {
      return (Number(a) || 0) - (Number(b) || 0);
    });

    Handlebars.registerHelper('multiply', (a: number, b: number) => {
      return (Number(a) || 0) * (Number(b) || 0);
    });

    Handlebars.registerHelper('divide', (a: number, b: number) => {
      return b !== 0 ? (Number(a) || 0) / (Number(b) || 0) : 0;
    });

    // Conditional helpers
    Handlebars.registerHelper('ifEquals', (a: any, b: any, options: any) => {
      return a === b ? options.fn(this) : options.inverse(this);
    });

    Handlebars.registerHelper('ifGreaterThan', (a: number, b: number, options: any) => {
      return a > b ? options.fn(this) : options.inverse(this);
    });

    // String helpers
    Handlebars.registerHelper('uppercase', (value: string) => {
      return value ? value.toString().toUpperCase() : '';
    });

    Handlebars.registerHelper('lowercase', (value: string) => {
      return value ? value.toString().toLowerCase() : '';
    });

    Handlebars.registerHelper('capitalize', (value: string) => {
      if (!value) return '';
      const str = value.toString();
      return str.charAt(0).toUpperCase() + str.slice(1);
    });

    // Array helpers
    Handlebars.registerHelper('first', (array: any[]) => {
      return array && array.length > 0 ? array[0] : null;
    });

    Handlebars.registerHelper('last', (array: any[]) => {
      return array && array.length > 0 ? array[array.length - 1] : null;
    });

    Handlebars.registerHelper('count', (array: any[]) => {
      return array ? array.length : 0;
    });

    // JSON stringify
    Handlebars.registerHelper('json', (value: any) => {
      return JSON.stringify(value);
    });
  }

  /**
   * Render a Handlebars template with the given data
   * @param template Handlebars template string
   * @param data Data object to pass to template
   * @returns Rendered HTML
   */
  render(template: string, data: any): string {
    try {
      if (!template) {
        return '';
      }

      const compiled = Handlebars.compile(template);
      const html = compiled(data || {});
      return html;
    } catch (error) {
      console.error('Handlebars render error:', error);
      return `<div class="alert alert-danger">Error rendering template: ${error.message}</div>`;
    }
  }

  /**
   * Render and sanitize HTML
   * @param template Handlebars template string
   * @param data Data object to pass to template
   * @returns Sanitized HTML safe for display
   */
  renderSafe(template: string, data: any): SafeHtml {
    const html = this.render(template, data);
    return this.sanitizer.bypassSecurityTrustHtml(html);
  }

  /**
   * Prepare panel data for Handlebars rendering
   * @param panelData Array of PanelPromptDataResultDto
   * @returns Formatted data object for templates
   */
  preparePanelData(panelData: any[]): any {
    if (!panelData || panelData.length === 0) {
      return { data: [] };
    }

    // If single prompt, flatten the data
    if (panelData.length === 1) {
      return {
        data: panelData[0].data || [],
        prompts: panelData
      };
    }

    // Multiple prompts - organize by prompt
    const organized: any = {
      data: [],
      prompts: panelData
    };

    panelData.forEach(pp => {
      organized[pp.promptUserPrompt] = pp.data || [];
    });

    return organized;
  }
}
