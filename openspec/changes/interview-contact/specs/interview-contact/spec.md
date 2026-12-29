## ADDED Requirements

### Requirement: The chat MUST offer a contact form when the visitor wants to arrange an interview
The chat MUST show the form without sending anything on the visitor's behalf.

#### Scenario: Visitor asks to arrange an interview
- **WHEN** the visitor writes that they want to arrange an interview, call or meeting
- **THEN** the reply points to the form and the form appears below it
- **AND** the reply does not promise a date, a call or a reply

#### Scenario: Visitor only asks about availability
- **WHEN** the visitor asks about notice period or availability
- **THEN** the chat answers without showing the form

#### Scenario: A call ends
- **WHEN** a voice call in which the visitor spoke ends
- **THEN** the chat offers the form

#### Scenario: Email is not configured
- **WHEN** no mail delivery is configured
- **THEN** the form, its button and any mention of it are absent, and submissions return HTTP `503`

### Requirement: Contacts MUST be stored before they are confirmed
The backend MUST store a valid contact before confirming it and MUST NOT delete it automatically.

#### Scenario: Valid contact
- **WHEN** the visitor sends a name and a valid email address
- **THEN** the backend stores it, returns HTTP `202` and emails Cristian with the visitor's address as `Reply-To`

#### Scenario: Email fails
- **WHEN** the mail server rejects or cannot receive the message
- **THEN** the contact stays stored and the backend tries again later

#### Scenario: Conversation
- **WHEN** the visitor unticks the conversation box, which is ticked by default
- **THEN** the conversation is neither sent nor stored

### Requirement: The contact endpoint MUST resist abuse
The backend MUST accept at most 3 contacts per visitor and 20 in total per UTC day by default, and MUST send email only to the configured recipient.

#### Scenario: Limit reached
- **WHEN** either limit is reached
- **THEN** the backend returns HTTP `429` with code `contact_limit` and the form shows Cristian's email address

#### Scenario: Hidden field is filled in
- **WHEN** a submission includes the hidden field
- **THEN** the backend returns HTTP `202` and stores nothing
