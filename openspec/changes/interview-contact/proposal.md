## Why

A recruiter who wants to arrange an interview has to leave the chat and write an email. Cristian does not find out unless they do. The chat should let them leave their details and notify him by email.

## What Changes

- **frontend**: a short form appears in the chat when the visitor wants to arrange an interview, after a voice call, and from a fixed button. The visitor fills it in and sends it.
- **backend**: the existing scope check also reports whether the visitor wants to arrange something. No extra provider request is made.
- **backend**: a contact endpoint validates and stores the details, then emails Cristian. A failed email is retried.
- **backend**: limits of 3 contacts per visitor and 20 in total per UTC day.
- The feature is hidden until email is configured.

## Non-goals

- Letting the model send email, or fill in or submit the form.
- Booking a date, reading a calendar or promising a reply time.
- Sending email to visitors.
- Collecting details by voice.

## Capabilities

### New Capabilities

- `interview-contact`: leaving contact details from the chat, their storage and the email notification.

### Modified Capabilities

None.

## Impact

- `backend/src/CvIa.Api`: `InterviewContactController`, `InterviewContactLimiter`, one migration.
- `backend/src/CvIa.Infrastructure`: contact store, mail sender and delivery service. New dependency: MailKit.
- `frontend/src/components/chat`, `frontend/src/lib/contact` and the API proxy route.
- `infra/docker-compose.yml`: optional mail credentials.
