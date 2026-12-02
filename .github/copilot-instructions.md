# Copilot Instructions

## Project Guidelines
- User prefers DynamicQuery API to return date/time values in a backend-neutral way, with frontend responsible for local-time conversion and presentation (including date-only display when needed).
- The SaaS app currently targets domestic US phone numbers only, and the user is considering SQL computed normalization to avoid duplicating normalization logic across API import/conversion paths.
- Use TemplateRecordType.Name mapped to entity type, and TemplateRecordType.Json model/sample data to drive available merge fields for templates.
- Prioritize architecture for scalability and strong atomicity, ensuring the database transaction completes before any message is sent.