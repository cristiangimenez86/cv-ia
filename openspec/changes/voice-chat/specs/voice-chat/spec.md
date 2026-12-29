## ADDED Requirements

### Requirement: Voice calls MUST be created by the backend
The backend MUST create voice sessions and keep the API key and session configuration out of browser responses.

#### Scenario: Visitor starts a call
- **WHEN** the browser posts a WebRTC offer and a supported language to `/api/v1/voice/sessions`
- **THEN** the backend returns the SDP answer and the call duration limit
- **AND** the response contains no key, instructions or session ID

#### Scenario: Supervision is unavailable
- **WHEN** the session is created but the server connection cannot attach
- **THEN** the backend returns an error without the SDP answer

#### Scenario: No provider key
- **WHEN** no provider key is configured
- **THEN** `GET /api/v1/voice/sessions` reports it as unavailable and the call button is hidden
- **AND** attempts to create a call return HTTP `503`

### Requirement: The browser MUST NOT configure the session
The session MUST only accept a close request from the browser data channel.

#### Scenario: Visitor tries to add instructions
- **WHEN** a modified client sends any event other than `session.close`
- **THEN** the session configuration does not permit it

### Requirement: Voice usage MUST be limited on the server
By default, the backend MUST limit each visitor to 15 minutes and all calls to 120 minutes per UTC day. One call may use all the time that its visitor has left.

#### Scenario: Call reaches its limit
- **WHEN** a call has used the time granted when it started
- **THEN** the backend closes it even if the browser does not

#### Scenario: Less time is left than a full call
- **WHEN** the visitor or the day has at least 60 seconds left, but less than a full call
- **THEN** the call starts and is limited to the time left

#### Scenario: Daily allowance is used up
- **WHEN** less than 60 seconds of the daily time are left
- **THEN** the backend returns HTTP `429` with `Retry-After` and does not contact the provider

#### Scenario: One visitor uses their allowance
- **WHEN** a visitor has less than 60 seconds left out of their 15 minutes per UTC day
- **THEN** the backend returns HTTP `429` with code `voice_visitor_limit`
- **AND** other visitors can still call

#### Scenario: Call ends early
- **WHEN** a call ends before its limit
- **THEN** the unused time returns to the daily allowance

#### Scenario: Call is abandoned
- **WHEN** a call has no speech transcript for 60 seconds
- **THEN** the backend closes it

### Requirement: Voice answers MUST follow the chat's grounding rules
The voice instructions MUST use the CV and Cristian's interview answers as the only source of facts, and MUST forbid invented facts and commitments.

#### Scenario: Unknown fact
- **WHEN** a visitor asks for something the sources do not say
- **THEN** the instructions require an answer without inventing it

#### Scenario: Offer or meeting
- **WHEN** a visitor proposes an amount, a date or a call
- **THEN** the instructions forbid accepting it and direct the visitor to the contact details

### Requirement: Visitors MUST know they are talking to an AI
The call MUST open by saying that the voice is an AI version of Cristian, and the interface MUST explain microphone and audio use.

#### Scenario: Before the call
- **WHEN** the visitor presses the call button
- **THEN** the notice about the AI voice, the microphone and the audio is shown before the microphone is requested

### Requirement: Visitors MUST be able to control the call
The interface MUST offer mute and hang-up controls and a transcript of both speakers.

#### Scenario: Mute
- **WHEN** the visitor mutes the microphone
- **THEN** no microphone audio is sent and the call continues

#### Scenario: Leaving the call
- **WHEN** the visitor hangs up or closes the chat
- **THEN** the call ends and the microphone is released

#### Scenario: Call on an Android phone
- **WHEN** a call starts on an Android phone without headphones
- **THEN** it is heard through the loudspeaker at the media volume
- **AND** the microphone is closed while the assistant speaks

#### Scenario: Call from the English site
- **WHEN** a call starts from the English site
- **THEN** the greeting is in English, with the voice configured for English

#### Scenario: Microphone denied
- **WHEN** the visitor denies microphone access
- **THEN** no session is created and the interface explains how to continue
