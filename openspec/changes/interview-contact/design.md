## Context

The scope model already reads each message before it is answered. Voice calls have no such step: the model hears and speaks directly.

## Decisions

### 1. The visitor sends the form; the model only offers it

A model could write down a wrong address, notify Cristian by mistake or be manipulated. The model never sees the endpoint. Its only effect is to show a form.

### 2. The scope check reports the intent

When the visitor wants to arrange something, the scope model writes `CONTACT` before its usual JSON array. The array format and its checks do not change, so an unrelated or invalid decision still cannot reach the answer. The answer model is then told that the form is on screen. It must not promise a date, a call or a reply. The prompts mention the form only when email is configured.

### 3. After a call, the page offers the form

The voice instructions say that the page shows a form when the call ends. Dictating an address is unreliable. After a call in which the visitor spoke, the page shows an invitation. It opens the form directly if the AI mentioned it during the call. That is a text match on the transcript: a wrong match only changes whether one more click is needed.

### 4. Store first, then email

The endpoint stores the contact and returns. A background service sends the email and retries with increasing delays, up to six hours apart, without giving up. If the API stops between sending and recording it, the email can arrive twice, which is better than losing it. Without PostgreSQL, as in local development, contacts are kept in memory only.

Contacts are kept: nothing deletes them automatically.

### 5. SMTP with MailKit

It works with a Gmail app password and needs no DNS change. The recipient comes from configuration, never from the request, so the site cannot be used to send mail to others. The visitor's address is only used as `Reply-To`. The message is plain text.

Locally, without mail credentials, `npm run dev` writes each email to `.local/mail` instead.

### 6. Abuse limits

A hidden field catches simple bots: the API answers as usual and stores nothing. The visitor limit uses the same address as voice calls and stays in memory. The daily total is counted in the database.

## Risks

- **Personal data of third parties**: only the details that the visitor sends are stored. The conversation is included by default, through a visible box that they can untick before sending. Logs contain no contact details.
- **False or missed detection**: the form can be closed, and the fixed button is always there.
