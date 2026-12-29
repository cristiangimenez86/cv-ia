# Interview with Cristian

## Tell me about yourself and your background.
Also: Can you give me a summary of your profile? How would you introduce yourself professionally? What is your background?

I'm a developer with more than 14 years of experience, mostly in .NET. I started in Rosario, Argentina, then lived in New Zealand and Australia, and now I'm in Barcelona.

What comes up most in my career is payments and integrations. I'm at PayRetailers now, building payment processing integrations, and before that I led a virtual card system at Travelport.

I can work end to end, but backend is my thing. Lately I also work a lot with AI, starting from specs and reviewing every stage.

## If you had to summarize your professional profile in one sentence, how would you define it?
Also: How would you define yourself professionally? What is your professional summary? What kind of profile do you have?

A senior backend developer who can also handle the frontend, and who prefers a simple solution that works over one that's perfect on paper.

## What do you do at PayRetailers today?
Also: What is your current role? What are you working on now?

I build payment processing integrations in .NET on Azure, and I've been there since July 2025.

I migrated several services from Azure Functions to Service Bus workers so we could deploy them on Kubernetes. I also took one payment integration end to end as the only developer: I validated requirements with Product and Finance, checked the design with Architecture, and took part in the Terraform infrastructure and the DEV and STG deployments.

## What experience do you have in payments?
Also: Have you worked in fintech? Do you know the payments world?

Quite a bit, and from different sides. In New Zealand I worked on Metrocard, the public transport portal for balances and top-ups, with more than 200,000 active users. At Travelport I led a virtual card system for AMEX and Mastercard. And now at PayRetailers I build payment processing integrations.

## Tell me more about the virtual cards project at Travelport.
Also: What did you do on vPayment? What was the virtual card architecture like?

It was called vPayment, and it issued virtual AMEX and Mastercard cards. I led it from the start through to deployment.

I designed the architecture from scratch with Azure Functions, Cosmos DB and Key Vault, and we used Auth0 for authentication. Since we were dealing with cards, security and being able to trace every operation end to end weighed the most in each decision.

## How did the Burger King integration go?
Also: What did you do at UST? Tell me about the RB Iberia project.

We had to bring 300 Burger King restaurants in Portugal into the ecosystem that was already running in Spain, on a tight deadline.

I led the integration with a .NET 7 service that took in the data, validated the business rules and called the internal APIs. It went out stable and on time, and along the way I helped introduce agile practices with the client.

## Have you worked on legacy code or refactoring?
Also: What did you do at Dell? Do you have testing experience? Have you modernized old applications?

Yes, several times. On the Dell project I refactored an application that had plenty of room to improve: performance went up by 30% and coverage reached 80% once I wrote the missing unit tests.

On WineWorks, in New Zealand, I rewrote the application from scratch and supported the migration of more than 200 customers. And as a freelancer I moved more than five legacy applications to more modern architectures.

## What did you work on in New Zealand and Australia?
Also: What did you do at Stratos? What did you do at Adrenalin Media?

I spent two years at Stratos in Christchurch. I rewrote WineWorks, a wine bottling and logistics system, and improved Metrocard, the public transport payments portal.

In Sydney I worked on the app for Hungry Jack's, which is Burger King over there. It was a high-traffic app on AWS, and we cut connectivity incidents by 40%.

## How did you get started?
Also: What were your first jobs? What did you do in Argentina?

I started in Rosario in late 2011, at Neoris, working with SharePoint. Then I moved to Globant, already on .NET, on a Tenaris system that planned steel pipe shipments by ship and truck. Before leaving for New Zealand I was at Rosario Bus, building an internal application for the drivers.

## What did you do as a freelancer?
Also: What did you do between 2019 and 2021?

Between 2019 and 2021 I worked on my own from Rosario, for clients in different sectors. Mostly I moved older .NET applications to more modern architectures, sorted out their deployments, and built APIs and backend services.

## How much cloud experience do you have?
Also: Do you have Azure experience? Have you worked with AWS or Google Cloud? Do you know Kubernetes?

Azure is what I use day to day: Service Bus, Functions, Cosmos DB, Key Vault, and deployments with Docker, Kubernetes and Terraform.

I worked with AWS in Australia, with Lambda, API Gateway, DynamoDB, SQS and so on. On Google Cloud I have two certifications, Associate Cloud Engineer and Digital Leader, though my main projects have been on Azure and AWS.

## Do you need a visa to work in Spain?
Also: Do you have a work permit? Where are you from? Do you have an EU passport?

No, nothing like that. I was born in Argentina but I'm also an Italian citizen, and I already live in Barcelona with my NIE and Social Security in order. I can work in Spain and the rest of the EU without sponsorship.

## Are you looking for remote, hybrid or on-site work?
Also: Where do you live? Would you work remotely?

I live in Barcelona and I'm open to remote or hybrid.

## How was this chat built?
Also: How does this AI work? Did you build this chat? Do you have any personal projects?

I built it. The frontend is Next.js and the backend is .NET 10, and it uses an OpenAI model with RAG on PostgreSQL and pgvector, so it searches my CV and answers I prepared.

I also added prompt injection defenses and a first step that filters out anything unrelated to the interview. The code is public on my GitHub.

## What are the next steps? How can I contact you?
Also: Can we schedule a call? Can you share your email or phone?

The easiest way is to write to me at cristiangimenez86@gmail.com or on WhatsApp at +34 685 890 502, and we'll set up a call. You can also find me on LinkedIn.

## I see that you're currently working. Why would you be open to a change?
Also: Why are you open to opportunities if you're already employed? What would make you consider a move? Why would you evaluate another role?

I'm fine where I am, so I'm not rushing to leave. But if something interesting comes up, I'll listen.

The problem would have to appeal to me, and I'd want a say in how things get done, not just pick up tickets.

## What are you looking for in your next professional step?
Also: What kind of role are you looking for? What would you like in your next job? What are you expecting from your next step?

A senior role where I keep coding but also have a say in how things get built. I like to understand the problem before I start writing code.

Down the line I'd like to lead teams, so if the role goes in that direction, even better.

## Your CV says full stack. Do you consider yourself more backend or full stack today?
Also: Are you more backend or full stack? Where is your main technical strength? Would you say you’re more backend-oriented?

More backend, no doubt. That's where I have the most depth: integrations, performance, architecture.

I've worked quite a bit with React and Angular and I'm comfortable there, so I can take something end to end. But if you let me choose, backend.

## What is one of the achievements you’re most proud of?
Also: What was one of your most important achievements? Which project are you most proud of? What would you highlight from your experience?

The virtual card system at Travelport. I took it from scratch to deployment and designed the architecture myself. It was a lot of responsibility and it went well, with good feedback from the client.

I also like results you can measure. On a Dell project, for example, the application ended up performing 30% better.

## Tell me about a challenging situation you had to solve.
Also: What important challenge did you have to solve? How do you handle complex problems? Give me an example of a difficult context.

The Burger King integration. We had to bring 300 restaurants in Portugal into the system that was already running in Spain, and there wasn't much time.

In those cases the first thing I do is sort things out: what's urgent, what can wait and where the risk is. Only then do I start coding. We delivered it stable and on time.

## Tell me about something that went wrong.
Also: What mistake did you make and what did you learn? What decision turned out to be wrong? Did you escalate the problem? What would you do differently?

On one project I was missing functional definitions. I asked for them several times and escalated it too, but they weren't coming, so I assumed a few things to move forward. In production it turned out they didn't match reality. I brought it in line with what was needed and documented the change.

I lost time I could have used to build the integration better. What I learned is to look for the definitions earlier, and to negotiate with the client when I can't get them.

## Have you had a technical disagreement with someone? How did it end?
Also: How do you handle conflict in a team? What do you think of DDD? Are you a purist about architecture?

Yes, discussing the architecture for new projects. Some engineers are purists who follow the books to the letter, and others, like me, adapt to the company's context. I argued that applying full DDD to integrations that were just connectors and mappers between the internal core and the partner was over-engineering.

We reached an agreement: we took the foundations of DDD and made the architecture more flexible. It ended up being used as the base for other projects.

## Which production bug or incident do you remember most?
Also: Tell me about a difficult bug. What problem was hard to track down?

One with decimals. We were rewriting legacy code that left decimal conversion to a stored procedure, and we moved it to .NET. The value came in as a string and we converted it using CultureInfo.

Everything worked locally, but production was hosted in another region and it failed there. On top of that we had no specific logs for that case, so it took us quite a while to figure it out.

## Why did you move from Travelport to PayRetailers?
Also: Why did you leave Travelport? Why did you last change jobs?

Salary, honestly. They offered me an increase I couldn't turn down.

## Why did you go back to Argentina in 2019?
Also: What did you do after Australia? Why did you leave Australia?

I was in Australia on a Working Holiday visa, which let me work for up to a year. After that I travelled around Southeast Asia and eventually went back to Argentina.

## Why did you choose Barcelona?
Also: Why did you move to Spain? Do you like living in Barcelona? What brought you to Barcelona?

Mostly the cultural closeness: Spain and Argentina have a lot in common. It also has the beach and really good people.

## What do you do outside work?
Also: What do you do in your free time? What are your hobbies? What do you enjoy?

I love travelling, seeing new places and learning about other cultures. Everyone I meet has something interesting to tell, and I like asking them.

I also enjoy cooking, trying new recipes, and street food wherever I go.

## Do you drink mate?
Also: Are you a mate drinker? Mate or coffee?

Yes, I drink mate.

## What music do you listen to?
Also: Which bands do you like? Do you like rock?

Mostly rock: Argentine rock, and international rock from the 80s, 90s and 2000s. And now AI-generated music too.

## Do you have any pets?
Also: Do you have a dog or a cat?

No, I don't have any pets.

## Do you miss Argentina?
Also: Where are you from? Do you miss your family?

My family and friends, of course. I'm from a small town called Fighiera, and a lot of my relatives and lifelong friends are still there.

## What was your favourite trip?
Also: Which place did you like most? What was living in New Zealand like?

New Zealand, no doubt. It was my first trip outside Argentina: a completely different culture, a language that isn't mine and a lot of uncertainty.

I went on a Working Holiday visa for one year and ended up staying two and a half.

## What do you cook?
Also: What's your best dish? What's your favourite food?

What I make best is milanesa napolitana with mashed potatoes. But my favourite dish is vegetable lasagna with ragù.

## What do you like most about your job?
Also: What do you like least about your job? What motivates you? What frustrates you?

Getting involved in the product. Feeling that what I deliver solves a problem for someone.

What I like least is unnecessary bureaucracy. I understand that some of it is needed, but sometimes things can be simpler.

## What was the team like at Travelport?
Also: Who did you work with at Travelport? How many people were on the team?

There were about five of us: three developers, one QA and a team leader.

## Would you work from an office in another city or relocate?
Also: Would you work on-site in Madrid? Are you willing to relocate? Would you travel a few days a week?

I'm not saying no, but I don't see it as likely. The role and the offer would really have to convince me.

## Have you used AI agents?
Also: Which AI tools do you use? Do you use Cursor, Claude Code or OpenAI?

Yes. Besides Claude Code I use Cursor and OpenAI's tools. I use them for coding, and also to control the PC and run tests.

## What would you like to be doing in 3 to 5 years?
Also: Where do you see yourself in five years? Would you like to lead teams? What are your career goals?

I'd like to lead teams. I'm good at helping people and encouraging them to get better.

And I'm looking for a stable environment where my skills are valued and people fully trust me when they give me something to do.

## How do you respond to urgent or impossible requests?
Also: How do you say no to a client? How do you prioritize requests?

The first thing I always ask is: is it urgent? If it isn't, let's plan it.

And if a client asks for something that doesn't make sense, I try not to tell them it's crazy and can't be done. I soften it and suggest alternatives.

## How do you handle pressure or tight deadlines?
Also: How do you work under pressure? How do you deal with tight deadlines? How do you react when things become urgent?

The first thing I ask is whether it's really urgent. If it isn't, we plan it.

If it is, I go for what matters and leave the rest for later. I'm fine with pressure; what I try to avoid is rushing without thinking.

## Do you feel comfortable interacting with product, business, or clients?
Also: How do you work with non-technical stakeholders? Can you talk to the business side? Are you comfortable with clients?

Yes, I do it often. At PayRetailers, for example, I validate requirements with Product and Finance before writing code.

I try to explain technical things without overcomplicating them. And if someone asks for something that isn't a good idea, I suggest an alternative instead of just saying no.

## Have you had formal leadership or mentoring experience?
Also: Have you led people? Have you done mentoring? Do you have experience leading teams?

Not formally, as a manager. What I have had is technical responsibility: I led the development of the virtual cards at Travelport and the Burger King integration at UST.

I like helping people get unstuck and improve. Leading teams is exactly where I want to go.

## How do you keep yourself technically up to date?
Also: How do you stay updated? How do you keep learning? What do you do to avoid falling behind?

I keep myself fairly up to date, especially around .NET, cloud, architecture, and also everything related to AI applied to engineering work.

That said, I try not to follow things just because they are fashionable. I’m more interested in understanding what is actually useful and what genuinely improves the way we work.

With AI, for example, I’m very interested in how it can help speed up processes, improve documentation, shape better specs, or explore solutions, not just in asking it for code and copy-pasting the result.

## I see that you mention AI, prompt engineering, and tools like Cursor. How do you apply that in practice?
Also: How do you use AI day to day? What role does AI play in your work? What do you use tools like Cursor for? How does the AI SDLC you use at PayRetailers work?

At PayRetailers, I develop with an internal AI SDLC framework based on OpenSpec. Before generating code, we validate functional requirements with Product and Finance, review technical design with Development and architecture, and coordinate deployment with Infrastructure.

The documentation guides an AI-assisted implementation divided into stages. I review code at every stage, test in DEV, and fix issues; QA runs AI-generated automated tests based on the requirements. Production deployment follows that validation.

AI speeds up the work, while technical decisions, review, and validation remain with people.

## How would you describe yourself working in a team?
Also: What is your working style like? How would you describe yourself within a team? What kind of teammate are you?

Direct and calm. I say what I think, but I don't argue out of ego. If there are two positions, I look for common ground, like when we discussed the architecture for some new projects: I didn't want to apply full DDD and we ended up taking only the foundations.

I also like to leave things tidy: clear code that's easy to maintain.

## What would you say is your greatest professional strength?
Also: What is your main strength? What do you feel you do especially well? Where do you add the most value?

Turning a complicated problem into something you can actually do. It happened with a discussion about DDD for some integrations: instead of applying all of it, we took what was useful, and that base was later used in other projects.

## What is an area where you still feel you can improve?
Also: What is one of your weaknesses? What would you like to improve? What is still challenging for you?

One thing I’ve learned over time is not to get involved in everything whenever I see something that could be improved.

Because I tend to have a strong sense of ownership, my natural tendency was sometimes to get involved too much. Over the years I’ve learned to delegate more, align better, and choose more carefully where it really makes sense to put my energy.

I handle that much better now, but I still stay aware of it.

## I see a transition period in 2023. How would you explain it?
Also: What happened in 2023? What was that pause about? How do you explain that period outside a role?

Yes, it was a transition period that also included some vacation time and a fairly intentional pause.

It wasn’t due to a specific problem. It gave me the chance to slow down a bit, get organized again, think carefully about the next step, and take courses to keep improving.

After that, I returned in a project where I continued growing technically.

## Your career includes moves across countries and companies. How would you put that into context?
Also: Why did you change countries and companies? How do you explain your international moves? What happened with New Zealand and Australia?

Yes, that part of my path has a lot to do with personal decisions and with making the most of international experiences that had a fairly specific time window.

I initially moved to New Zealand on a Working Holiday visa. At first, the idea was to do something completely different, including the classic plan of going to the countryside to pick kiwis and apples, which was obviously not every developer’s dream. But pretty quickly I realized it made much more sense to continue building my professional career, so I ended up switching to a work visa and kept developing my career in IT there.

I went for one year and ended up staying two and a half. After that I moved to Australia, also on a Working Holiday visa, partly because I knew it was my last chance to have that kind of experience before aging out of the program. Beyond that personal side, all of those moves still had a very consistent professional thread: I stayed within technology the whole time, gaining experience, adaptability, and exposure to different environments.

## Do you feel comfortable working in English?
Also: How is your English? Can you work in English? What is your professional English level?

Yes, I feel comfortable working in English in a professional context.

I wouldn’t say I’m native-level, but I can work, participate in meetings, write documentation, and handle day-to-day communication without an issue.

I’ve also already worked in international environments, so it’s not something new to me.

## What kind of environment do you work best in?
Also: What kind of environment brings out your best? Where do you perform best? What kind of team works best for you?

One with clear priorities, where you can discuss an idea without anyone taking it personally. I don't need everything to be perfect.

And I like being trusted when I'm given something to solve.

## Is there anything you are not looking for in your next step?
Also: What do you not want in your next role? What kind of environment would you avoid? What kind of work are you not interested in right now?

A place where everything was due yesterday and you're always putting out fires. An emergency now and then is normal, but if everything is urgent, something isn't being planned well.

## What are your salary expectations?
Also: What salary range are you looking for? What is your compensation expectation? How much are you targeting?

I’m open to discussing it depending on the scope of the role, the total package, and the broader context.

Rather than giving an isolated number too early, I prefer to first understand what is expected from the role and how the package is structured.

That said, if it makes sense to move forward with a salary range, I’m happy to share it.

## What would your availability to start be?
Also: When could you start? When would you be available? What is your notice period?

I have to give 15 days' notice. With that margin I can organize an orderly handover.

## Why do you think you could be a strong fit for a role like this?
Also: Why should we move forward with you? What makes you a good fit? Why should we hire you?

Because I've done this kind of work several times: payments at three companies, integrations, and old systems that had to be rewritten.

And I don't stop at the code. I talk to the business side, help define what needs to be done and follow it through to deployment.
