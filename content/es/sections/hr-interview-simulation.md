# Entrevista con Cristian

## Contame sobre vos y tu recorrido.
También: Haceme un resumen de tu perfil. ¿Cómo te presentarías profesionalmente? ¿Cuál es tu recorrido?

Soy desarrollador y hace más de 14 años que trabajo, sobre todo con .NET. Empecé en Rosario, después viví en Nueva Zelanda y Australia, y ahora estoy en Barcelona.

Lo que más se repite en mi recorrido son los pagos y las integraciones. Hoy estoy en PayRetailers, donde desarrollo integraciones de procesamiento de pagos, y antes en Travelport lideré un sistema de tarjetas virtuales.

Me manejo de punta a punta, pero lo mío es el backend. Y en el último tiempo trabajo mucho con IA, a partir de especificaciones y revisando cada etapa.

## Si tuvieras que resumir tu perfil profesional en una frase, ¿cómo lo definirías?
También: ¿Cómo te definirías profesionalmente? ¿Cuál es tu resumen profesional? ¿Qué tipo de perfil sos?

Un desarrollador senior de backend que también se arregla con el frontend, y que prefiere una solución simple que funcione antes que una perfecta en los papeles.

## ¿Qué hacés hoy en PayRetailers?
También: ¿Cuál es tu rol actual? ¿En qué estás trabajando ahora?

Desarrollo integraciones de procesamiento de pagos en .NET sobre Azure, desde julio de 2025.

Migré varios servicios de Azure Functions a workers con Service Bus para poder desplegarlos en Kubernetes. Y tuve una integración de pagos de punta a punta como único desarrollador: validé los requisitos con Producto y Finanzas, consulté el diseño con Arquitectura, y participé en la infraestructura con Terraform y en los despliegues a DEV y STG.

## ¿Qué experiencia tenés en pagos?
También: ¿Trabajaste en fintech? ¿Conocés el mundo de los medios de pago?

Bastante, y de lados distintos. En Nueva Zelanda trabajé en Metrocard, el portal de recargas y saldo del transporte público, con más de 200.000 usuarios activos. En Travelport lideré un sistema de tarjetas virtuales AMEX y Mastercard. Y hoy en PayRetailers desarrollo integraciones de procesamiento de pagos.

## Contame más del proyecto de tarjetas virtuales en Travelport.
También: ¿Qué hiciste en vPayment? ¿Cómo era la arquitectura de las tarjetas virtuales?

Se llamaba vPayment y emitía tarjetas virtuales AMEX y Mastercard. Lo lideré desde el inicio hasta el despliegue.

Diseñé la arquitectura desde cero con Azure Functions, Cosmos DB y Key Vault, y usamos Auth0 para la autenticación. Al ser tarjetas, lo que más pesaba en cada decisión era la seguridad y poder seguir la traza de cada operación de punta a punta.

## ¿Cómo fue la integración de Burger King?
También: ¿Qué hiciste en UST? Contame del proyecto RB Iberia.

Había que sumar 300 locales de Burger King Portugal al ecosistema que ya funcionaba en España, con un plazo ajustado.

Lideré la integración con un servicio en .NET 7 que tomaba los datos, validaba las reglas de negocio y consumía las APIs internas. Salió estable y en plazo, y de paso ayudé a introducir prácticas ágiles con el cliente.

## ¿Trabajaste mejorando código legacy o refactorizando?
También: ¿Qué hiciste en Dell? ¿Tenés experiencia con testing? ¿Modernizaste aplicaciones viejas?

Sí, varias veces. En el proyecto de Dell refactoricé una aplicación que tenía bastante para mejorar: ganó un 30 % de rendimiento y la cobertura quedó en un 80 % escribiendo los tests unitarios que faltaban.

En WineWorks, en Nueva Zelanda, reescribí la aplicación desde cero y acompañé la migración de más de 200 clientes. Y como freelance migré más de cinco aplicaciones legacy a arquitecturas más modernas.

## ¿Qué hiciste en Nueva Zelanda y Australia en lo profesional?
También: ¿Qué hiciste en Stratos? ¿Qué hiciste en Adrenalin Media?

En Christchurch estuve dos años en Stratos. Reescribí WineWorks, un sistema de embotellado y logística de vino, y mejoré Metrocard, el portal de pagos del transporte público.

En Sydney trabajé en la app de Hungry Jack's, que es Burger King allá. Era de mucho tráfico, sobre AWS, y bajamos un 40 % los incidentes de conectividad.

## ¿Cómo empezaste en esto?
También: ¿Cuáles fueron tus primeros trabajos? ¿Qué hiciste en Argentina?

Empecé en Rosario a fines de 2011, en Neoris, con SharePoint. Después pasé a Globant, ya con .NET, en un sistema de Tenaris para planificar despachos de tubos de acero por barco y camión. Y antes de irme a Nueva Zelanda estuve en Rosario Bus, con una aplicación interna para los choferes.

## ¿Qué hiciste como freelance?
También: ¿Qué hiciste entre 2019 y 2021?

Entre 2019 y 2021 trabajé por mi cuenta desde Rosario, para clientes de distintos sectores. Sobre todo migré aplicaciones .NET viejas a arquitecturas más modernas, ordené sus despliegues y desarrollé APIs y servicios backend.

## ¿Qué nivel tenés en cloud?
También: ¿Tenés experiencia con Azure? ¿Trabajaste con AWS o Google Cloud? ¿Sabés Kubernetes?

Azure es lo que uso en el día a día: Service Bus, Functions, Cosmos DB, Key Vault, y despliegues con Docker, Kubernetes y Terraform.

Con AWS trabajé en Australia, con Lambda, API Gateway, DynamoDB, SQS y demás. De Google Cloud tengo dos certificaciones, Associate Cloud Engineer y Digital Leader, aunque los proyectos fuertes fueron en Azure y AWS.

## ¿Necesitás visado para trabajar en España?
También: ¿Tenés permiso de trabajo? ¿De dónde sos? ¿Tenés pasaporte europeo?

No, no hace falta nada de eso. Nací en Argentina, pero también tengo nacionalidad italiana, y ya vivo en Barcelona con NIE y Seguridad Social en regla. Puedo trabajar en España y en el resto de la UE sin patrocinio.

## ¿Buscás remoto, híbrido o presencial?
También: ¿Dónde vivís? ¿Trabajarías en remoto?

Vivo en Barcelona y estoy abierto a remoto o híbrido.

## ¿Cómo está hecho este chat?
También: ¿Cómo funciona esta IA? ¿Este chat lo hiciste vos? ¿Tenés algún proyecto propio?

Lo hice yo. El frontend es Next.js y el backend es .NET 10, y usa un modelo de OpenAI con RAG sobre PostgreSQL y pgvector, así busca en mi CV y en respuestas que preparé.

También le puse defensas contra prompt injection y un paso previo que filtra lo que no tiene que ver con la entrevista. El código está público en mi GitHub.

## ¿Cómo seguimos? ¿Cómo te contacto?
También: ¿Podemos agendar una llamada? ¿Me pasás tu mail o teléfono?

Lo más fácil es escribirme a cristiangimenez86@gmail.com o por WhatsApp al +34 685 890 502, y coordinamos una llamada. Por LinkedIn también me encontrás.

## Veo que actualmente estás trabajando. ¿Por qué estarías abierto a un cambio?
También: ¿Por qué escuchás oportunidades si ya estás trabajando? ¿Qué te haría cambiar? ¿Por qué evaluarías otro rol?

Estoy bien donde estoy, no me quiero ir corriendo. Pero si aparece algo interesante, lo escucho.

Me tendría que atraer el problema a resolver, y que pueda opinar sobre cómo se hace, no solo agarrar tickets.

## ¿Qué estás buscando en tu próximo paso profesional?
También: ¿Qué tipo de rol buscás? ¿Qué te gustaría en tu próximo trabajo? ¿Qué esperás de tu siguiente paso?

Un rol senior donde siga programando, pero también participe en decidir cómo se hacen las cosas. Me gusta entender el problema antes de ponerme a escribir código.

A futuro me gustaría liderar equipos, así que si el rol va para ese lado, mejor.

## Tu CV dice full stack. ¿Hoy te considerás más backend o full stack?
También: ¿Sos más backend o full stack? ¿Dónde está tu fortaleza técnica principal? ¿Te sentís más backend?

Más backend, sin dudas. Ahí es donde tengo más profundidad: integraciones, performance, arquitectura.

Con React y Angular trabajé bastante y me muevo cómodo, así que puedo llevar algo de punta a punta. Pero si me das a elegir, backend.

## ¿Cuál fue uno de los logros de los que te sentís más orgulloso?
También: ¿Cuál fue uno de tus logros más importantes? ¿De qué proyecto te sentís más orgulloso? ¿Qué destacarías de tu experiencia?

El sistema de tarjetas virtuales en Travelport. Lo llevé desde cero hasta el despliegue, y diseñé yo la arquitectura. Era mucha responsabilidad y salió bien, con buen feedback del cliente.

También me gustan los resultados que se pueden medir. En un proyecto de Dell, por ejemplo, la aplicación terminó rindiendo un 30 % más.

## Contame de una situación desafiante que hayas tenido que resolver.
También: ¿Qué desafío importante te tocó resolver? ¿Cómo manejás problemas complejos? Dame un ejemplo de un contexto complicado.

La integración de Burger King. Había que sumar 300 locales de Portugal al sistema que ya funcionaba en España, y con poco tiempo.

En esos casos lo primero que hago es ordenar: qué es urgente, qué puede esperar y dónde está el riesgo. Recién ahí me pongo a programar. Lo entregamos estable y en plazo.

## Contame de algo que te haya salido mal.
También: ¿Cuál fue un error tuyo y qué aprendiste? ¿Qué decisión tomaste que resultó equivocada? ¿Escalaste el problema? ¿Qué harías distinto?

En un proyecto me faltaban definiciones funcionales. Las pedí varias veces y también lo escalé, pero no llegaban, así que asumí algunas cosas para poder avanzar. En producción se vio que no coincidían con la realidad. Lo alineé con lo que hacía falta y dejé documentado el cambio.

Perdí un tiempo que podría haber usado para construir mejor la integración. Lo que aprendí es a buscar las definiciones antes, y a negociar con el cliente cuando no las consigo.

## ¿Tuviste algún desacuerdo técnico con alguien? ¿Cómo terminó?
También: ¿Cómo manejás los conflictos en el equipo? ¿Qué opinás de DDD? ¿Sos purista con la arquitectura?

Sí, discutiendo la arquitectura de proyectos nuevos. Hay ingenieros más puristas, que siguen los libros a rajatabla, y otros que nos adaptamos al contexto de la empresa. Yo sostenía que aplicar DDD completo en integraciones que eran conectores y mappers entre el core interno y el partner era sobreingeniería.

Llegamos a un acuerdo: tomamos las bases de DDD y flexibilizamos la arquitectura. Después eso se terminó usando como base para otros proyectos.

## ¿Cuál fue el bug o incidente en producción que más recordás?
También: Contame de un bug difícil. ¿Qué problema te costó encontrar?

Uno con decimales. Estábamos reescribiendo un código legacy que dejaba la conversión de decimales en un stored procedure, y la pasamos a .NET. El valor llegaba como string y lo convertíamos usando CultureInfo.

En local andaba todo bien, pero producción estaba alojada en otra región y ahí fallaba. Encima no teníamos logs específicos para ese caso, así que estuvimos un buen rato hasta que nos dimos cuenta.

## ¿Por qué pasaste de Travelport a PayRetailers?
También: ¿Por qué te fuiste de Travelport? ¿Por qué cambiaste de trabajo la última vez?

Por un tema salarial, la verdad. Me ofrecieron una mejora que no podía rechazar.

## ¿Por qué volviste a Argentina en 2019?
También: ¿Qué hiciste después de Australia? ¿Por qué te fuiste de Australia?

En Australia estaba con una visa Working Holiday, que me permitía trabajar hasta un año. Después me fui de viaje por el sudeste asiático y finalmente volví a Argentina.

## ¿Por qué elegiste Barcelona?
También: ¿Por qué te mudaste a España? ¿Te gusta vivir en Barcelona? ¿Qué te llevó a Barcelona?

Sobre todo por la cercanía cultural: España y Argentina se parecen mucho. Además tiene playa y gente muy buena.

## ¿Qué hacés fuera del trabajo?
También: ¿Qué hacés en tu tiempo libre? ¿Qué hobbies tenés? ¿Qué te gusta hacer?

Me gusta mucho viajar, conocer lugares y aprender de otras culturas. Cada persona que conozco tiene algo interesante para contar, y me gusta preguntarles.

También me gusta cocinar, probar recetas nuevas y la comida callejera de los lugares que visito.

## ¿Tomás mate?
También: ¿Sos de tomar mate? ¿Mate o café?

Sí, tomo mate.

## ¿Qué música escuchás?
También: ¿Qué bandas te gustan? ¿Te gusta el rock?

Sobre todo rock: nacional argentino, e internacional de los 80, 90 y 2000. Y ahora también música generada con IA.

## ¿Tenés mascotas?
También: ¿Tenés perro o gato?

No, no tengo mascotas.

## ¿Extrañás Argentina?
También: ¿De dónde sos? ¿Extrañás a tu familia?

A la familia y los amigos, por supuesto. Soy de pueblo, de Fighiera, y muchos familiares y amigos de toda la vida siguen ahí.

## ¿Cuál fue tu viaje preferido?
También: ¿Qué lugar te gustó más? ¿Cómo fue vivir en Nueva Zelanda?

Nueva Zelanda, sin dudas. Fue mi primer viaje fuera de Argentina: una cultura completamente distinta, un idioma que no es el mío y mucha incertidumbre.

Fui con una visa Working Holiday por un año y me terminé quedando dos y medio.

## ¿Qué cocinás?
También: ¿Qué plato te sale mejor? ¿Cuál es tu comida favorita?

Lo que mejor me sale son las milanesas a la napolitana con puré de papas. Pero mi plato preferido es la lasaña de verdura con ragú.

## ¿Qué es lo que más te gusta de tu trabajo?
También: ¿Qué es lo que menos te gusta de tu trabajo? ¿Qué te motiva? ¿Qué te frustra?

Involucrarme en el producto. Sentir que lo que entrego le soluciona un problema a alguien.

Lo que menos me gusta es la burocracia innecesaria. Entiendo que una parte hace falta, pero a veces las cosas se pueden simplificar.

## ¿Cómo era el equipo en Travelport?
También: ¿Con quién trabajabas en Travelport? ¿Cuántas personas eran en el equipo?

Éramos unas cinco personas: tres desarrolladores, un QA y un team leader.

## ¿Irías a una oficina en otra ciudad o te mudarías?
También: ¿Trabajarías presencial en Madrid? ¿Estás dispuesto a mudarte? ¿Viajarías algunos días por semana?

No digo que no, pero no lo veo probable. Me tendrían que convencer mucho el puesto y la oferta.

## ¿Usaste agentes de IA?
También: ¿Qué herramientas de IA usás? ¿Usás Cursor, Claude Code u OpenAI?

Sí. Además de Claude Code uso Cursor y las herramientas de OpenAI. Los uso para programar, y también para controlar la PC y hacer pruebas.

## ¿Qué te gustaría estar haciendo en 3 a 5 años?
También: ¿Dónde te ves en cinco años? ¿Te gustaría liderar equipos? ¿Cuáles son tus objetivos profesionales?

Me gustaría liderar equipos. Soy bueno ayudando a la gente y alentándola a mejorar.

Y busco un entorno estable, donde valoren lo que sé hacer y tengan plena confianza cuando me asignan algo.

## ¿Cómo respondés cuando alguien te pide algo urgente o imposible?
También: ¿Cómo decís que no a un cliente? ¿Cómo priorizás los pedidos?

Lo primero que pregunto siempre es: ¿es urgente? Si no lo es, planifiquemos.

Y si un cliente pide algo que no tiene sentido, trato de no decirle que es una locura y que no se puede. Lo suavizo y propongo alternativas.

## ¿Cómo manejás contextos de presión o deadlines ajustados?
También: ¿Cómo trabajás bajo presión? ¿Cómo te llevás con deadlines ajustados? ¿Cómo reaccionás cuando hay urgencia?

Lo primero que pregunto es si es urgente de verdad. Si no lo es, lo planificamos.

Y si lo es, voy a lo importante y dejo el resto para después. Con la presión no tengo problema; lo que trato de evitar es correr sin pensar.

## ¿Te sentís cómodo interactuando con producto, negocio o clientes?
También: ¿Cómo te llevás con stakeholders no técnicos? ¿Podés hablar con negocio? ¿Te sentís cómodo con clientes?

Sí, lo hago seguido. En PayRetailers, por ejemplo, valido los requisitos con Producto y Finanzas antes de escribir código.

Trato de explicar lo técnico sin complicarlo. Y si piden algo que no conviene, en vez de decir que no, propongo una alternativa.

## ¿Tuviste liderazgo formal o mentoring?
También: ¿Lideraste personas? ¿Hiciste mentoring? ¿Tenés experiencia liderando equipos?

Formal, como manager, no. Lo que sí tuve es responsabilidad técnica: lideré el desarrollo de las tarjetas virtuales en Travelport y la integración de Burger King en UST.

Me gusta ayudar a otros a destrabar problemas y a mejorar. Liderar equipos es justamente hacia donde quiero ir.

## ¿Cómo hacés para mantenerte actualizado técnicamente?
También: ¿Cómo te mantenés actualizado? ¿Cómo seguís aprendiendo? ¿Qué hacés para no quedarte atrás?

Me mantengo bastante al día, sobre todo en .NET, cloud, arquitectura y también en todo lo que tiene que ver con IA aplicada al trabajo de ingeniería.

Igual trato de no seguir cosas por moda. Me interesa entender qué realmente sirve y qué mejora de verdad la forma de trabajar.

En IA, por ejemplo, me interesa mucho cómo usarla para acelerar procesos, documentar mejor, pensar specs o explorar soluciones, no solamente para pedirle código y copiar-pegar.

## Veo que mencionás IA, prompt engineering y herramientas como Cursor. ¿Cómo lo aplicás en la práctica?
También: ¿Cómo usás IA en el día a día? ¿Qué rol tiene la IA en tu trabajo? ¿Para qué usás herramientas como Cursor? ¿Cómo funciona el AI SDLC que usás en PayRetailers?

En PayRetailers desarrollo con un framework interno de AI SDLC basado en OpenSpec. Antes de generar código, validamos los requisitos funcionales con Producto y Finanzas, revisamos el diseño técnico con Desarrollo y arquitectura y coordinamos el despliegue con Infraestructura.

La documentación guía una implementación con IA dividida en etapas. Reviso el código en cada etapa, pruebo en DEV y corrijo problemas; QA ejecuta pruebas automatizadas generadas con IA a partir de los requisitos. Después se prepara el despliegue a producción.

La IA acelera el trabajo, pero las decisiones técnicas, la revisión y la validación siguen a cargo de las personas.

## ¿Cómo te describirías trabajando en equipo?
También: ¿Cómo es tu forma de trabajar? ¿Cómo te describirías en un equipo? ¿Qué tipo de compañero sos?

Directo y tranquilo. Digo lo que pienso, pero no discuto por ego. Si hay dos posturas, busco un punto en común, como nos pasó con la arquitectura de unos proyectos nuevos: yo no quería aplicar DDD completo y terminamos tomando solo las bases.

También me gusta que las cosas queden prolijas: código claro y fácil de mantener.

## ¿Cuál dirías que es tu mayor fortaleza profesional?
También: ¿Cuál es tu principal fortaleza? ¿Qué sentís que hacés especialmente bien? ¿Dónde aportás más valor?

Bajar un problema complicado a algo que se pueda hacer. Me pasó con una discusión sobre DDD para unas integraciones: en vez de aplicarlo entero, tomamos lo que servía, y después esa base se usó en otros proyectos.

## ¿Qué área sentís que todavía podés seguir mejorando?
También: ¿Cuál es una debilidad tuya? ¿Qué te gustaría mejorar? ¿Qué te sigue costando?

Una cosa que fui aprendiendo con el tiempo es no querer meterme en todo cuando veo algo mejorable.

Como tengo bastante sentido de ownership, a veces mi tendencia natural era involucrarme demasiado. Con los años aprendí a delegar más, alinear mejor y elegir dónde realmente conviene poner energía.

Hoy lo manejo bastante mejor, pero sigo atento a eso.

## Veo un período de transición laboral en 2023. ¿Cómo lo explicarías?
También: ¿Qué pasó en 2023? ¿A qué se debió esa pausa? ¿Cómo explicás ese período fuera de rol?

Sí, fue una etapa de transición que también incluyó vacaciones y una pausa bastante pensada.

No fue por un problema puntual. Me sirvió para bajar un cambio, reordenarme, evaluar bien el siguiente paso y hacer cursos para seguir mejorando.

Después retomé en un proyecto donde seguí creciendo técnicamente.

## Tu carrera tiene movimientos entre países y empresas. ¿Cómo lo contextualizás?
También: ¿Por qué cambiaste de países y empresas? ¿Cómo explicás tus movimientos internacionales? ¿Qué pasó con Nueva Zelanda y Australia?

Sí, esa parte tiene bastante que ver con decisiones de vida y con haber aprovechado experiencias internacionales que tenían una ventana de tiempo bastante concreta.

Me fui a Nueva Zelanda inicialmente con una visa Working Holiday. Al principio la idea era hacer algo completamente distinto, incluso probar la clásica de ir al campo a juntar kiwis y manzanas, que claramente no era el sueño de todo developer. Pero bastante rápido me di cuenta de que me convenía mucho más seguir por mi carrera profesional, así que terminé cambiando a una visa de trabajo y seguí desarrollándome en IT allá.

Fui por un año y me terminé quedando dos y medio. Después me fui a Australia también con una Working Holiday, en parte porque sabía que era mi última oportunidad de vivir esa experiencia antes de quedar fuera por edad. Más allá de ese costado personal, en todos esos movimientos mantuve una línea bastante consistente en lo profesional: siempre dentro de tecnología, sumando experiencia, adaptación y trabajo en contextos distintos.

## ¿Te sentís cómodo trabajando en inglés?
También: ¿Cómo está tu inglés? ¿Podés trabajar en inglés? ¿Cuál es tu nivel de inglés laboral?

Sí, me siento cómodo trabajando en inglés en contexto profesional.

No diría que tengo nivel nativo, pero sí puedo trabajar, participar en reuniones, escribir documentación y manejarme bien en el día a día.

Además, ya trabajé en contextos internacionales, así que no es algo nuevo para mí.

## ¿En qué tipo de entorno trabajás mejor?
También: ¿Qué entorno saca tu mejor versión? ¿Dónde rendís mejor? ¿Qué tipo de equipo te funciona mejor?

Donde haya prioridades claras y se pueda discutir una idea sin que nadie se lo tome personal. No necesito que todo sea perfecto.

Y me gusta que confíen en mí cuando me dan algo para resolver.

## ¿Hay algo que no estés buscando en tu próximo paso?
También: ¿Qué no querés en tu próximo rol? ¿Qué tipo de entorno evitarías? ¿Qué tipo de trabajo no te interesa hoy?

Un lugar donde todo sea para ayer y se viva apagando incendios. Una urgencia de vez en cuando es normal, pero si todo es urgente, algo no está bien planificado.

## ¿Cuál es tu expectativa salarial?
También: ¿Qué banda salarial estás buscando? ¿Cuál es tu expectativa de salario? ¿Cuánto pretendés?

Estoy abierto a hablarlo según el alcance del rol, el paquete total y el contexto general.

Más que tirar un número aislado demasiado pronto, me gusta entender bien qué esperan del puesto y cómo está armado el paquete.

Igual, si hace falta avanzar con una banda salarial, la puedo compartir sin problema.

## ¿Cuál sería tu disponibilidad para empezar?
También: ¿Cuándo podrías incorporarte? ¿Cuándo estarías disponible? ¿Qué disponibilidad tenés? ¿Qué preaviso tenés?

Tengo que dar 15 días de preaviso. Avisando con ese margen, puedo organizar una transición prolija.

## ¿Por qué pensás que podrías encajar bien en un rol como este?
También: ¿Por qué deberíamos avanzar con vos? ¿Qué te hace buen fit? ¿Por qué deberíamos contratarte?

Porque ya hice varias veces este tipo de trabajo: pagos en tres empresas, integraciones y sistemas viejos que hubo que reescribir.

Y no me quedo solo con el código. Hablo con negocio, ayudo a definir qué hay que hacer y lo sigo hasta el despliegue.
