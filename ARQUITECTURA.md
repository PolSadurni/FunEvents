# FunEvents: arquitectura del sistema de venta de entradas

## 1. Punto de partida

FunEvents vende entradas por tres canales: su portal web, sus oficinas en todo el mundo y los colaboradores. Todos venden **el mismo inventario**, así que el sistema debe:

- No vender nunca más entradas de las que hay.
- Dar el mismo trato a todos los canales.
- Permitir que cada colaborador use su propio portal o punto de venta.
- Aguantar picos de demanda cuando sale a la venta un evento popular.

## 2. Vista general

```mermaid
flowchart TB
    subgraph Canales
        WEB[Portal web]
        OFI[Aplicación de oficinas]
        COL[Portales y TPV de colaboradores]
    end

    GW[API Gateway y balanceador<br/>autenticación y límites]

    subgraph APP[API de FunEvents: monolito modular, varias copias]
        CAT[Catálogo]
        RES[Inventario y reservas]
        PED[Pedidos]
        PAG[Pagos]
        ENT[Entradas]
        CLB[Colaboradores]
        CAT ~~~ PED
        RES ~~~ PAG
        CLB ~~~ ENT
    end

    BD[(PostgreSQL)]
    CACHE[(Redis<br/>caché del catálogo)]
    COLA[[Cola de mensajes]]
    WRK[Procesos en segundo plano]
    PSP[Pasarelas de pago]
    EXT[Email y webhooks]

    WEB --> GW
    OFI --> GW
    COL --> GW
    GW --> APP
    APP --> BD
    APP --> CACHE
    APP --> COLA
    APP <--> PSP
    COLA --> WRK
    WRK --> EXT
```

**Todos los canales usan la misma API.** Ninguno tiene lógica de venta propia, de modo que las reglas están en un único sitio.

| Módulo | Responsabilidad |
|---|---|
| Catálogo | Eventos, fechas, recintos y precios |
| Inventario y reservas | Disponibilidad, bloqueo temporal y cupos |
| Pedidos | Compra y su estado |
| Pagos | Cobros y devoluciones con las pasarelas |
| Entradas | Emisión y validación del código QR |
| Colaboradores | Credenciales y cupos |

## 3. Decisiones principales

### Monolito modular
Una sola aplicación, dividida en módulos con límites claros.

- **Por qué:** la reserva y el pedido se guardan en una única transacción, hay menos piezas que operar y los despliegues son más sencillos.
- **Disponibilidad:** se ejecutan varias copias detrás de un balanceador. Si una cae, las demás siguen atendiendo. PostgreSQL tiene dos réplicas en máquinas distintas y cada venta espera la confirmación de al menos una, de modo que otra puede tomar el relevo sin perder ventas.
- **Contrapartida:** se escala la aplicación entera. Si un módulo lo necesitara, se podría separar más adelante.

### PostgreSQL decide si hay entradas
La disponibilidad se comprueba y se descuenta en **una sola operación** de base de datos. Redis solo acelera las consultas del catálogo y nunca decide una venta.

### Dos tipos de aforo
- **Entrada general** (la mayoría de conciertos): se descuenta una cantidad del total disponible.
- **Butaca numerada** (teatro): cada butaca del evento tiene su propio estado y se reserva una concreta.

En ambos casos se aplica la misma regla: comprobar y reservar en una sola operación.

### Tareas lentas fuera de la compra
Los emails, los PDF y los avisos a colaboradores se envían a una cola. Si el correo falla, la venta no se ve afectada y el envío se reintenta.

## 4. Proceso de compra

```mermaid
stateDiagram-v2
    [*] --> Pendiente: reserva (bloquea entradas)
    Pendiente --> Confirmada: pago correcto
    Pendiente --> Caducada: pasan 10 minutos
    Caducada --> Confirmada: pago tardío y quedan entradas
    Caducada --> Reembolsada: pago tardío y no quedan entradas
    Confirmada --> [*]
    Reembolsada --> [*]
```

1. El cliente elige las entradas y se bloquean durante un tiempo máximo configurable, por ejemplo 10 minutos.
2. Si paga a tiempo, la reserva se confirma y se emiten las entradas.
3. Si no paga, las entradas vuelven a la venta. El cliente ve que su tiempo ha terminado y regresa al paso anterior.
4. Si el pago se confirma después de caducar, se intenta reservar de nuevo. Si ya no quedan entradas, se devuelve el dinero y se le explica claramente en pantalla y por email.

Cada compra lleva un **identificador único generado por el cliente** (`Idempotency-Key`), que se guarda junto con la reserva. Si el cliente repite la petición por un corte de red, recibe la misma reserva y no una segunda.

## 5. Canales

### Portal web
Es el canal principal y el que recibe los picos de demanda. Está disponible en varios idiomas, y las páginas e imágenes se sirven desde una CDN para que carguen rápido en cualquier país.

Los clientes se identifican con usuario y contraseña o con un proveedor externo. El pago se hace en la página de la pasarela, por lo que FunEvents no almacena datos de tarjetas.

### Oficinas
Los empleados entran con su cuenta corporativa. Las fechas se guardan en UTC y se muestran en la hora local del evento, y cada venta registra su moneda.

Para los cortes de internet, cada oficina tiene un **router con conexión 4G/5G de respaldo**.

### Colaboradores
Hay dos formas de trabajar con FunEvents, según los medios de cada colaborador:

- **Con sistema propio:** integra la API en su portal o punto de venta y diseña la experiencia a su gusto.
- **Sin sistema propio:** usa la misma aplicación que las oficinas, con permisos limitados a sus ventas.

La API es pública, documentada y versionada:

- Cada colaborador tiene sus propias credenciales (OAuth 2.0) y límite de peticiones.
- Un entorno de pruebas les permite desarrollar sin afectar a ventas reales.
- Los webhooks firmados les avisan de cambios, como la cancelación de un evento.

El **cupo de entradas es parametrizable por colaborador y evento**. Sin cupo, vende del inventario común.

## 6. Seguridad y operación

- Comunicaciones cifradas y permisos distintos para clientes, empleados y colaboradores.
- Registros, métricas y trazas centralizados, con alertas sobre pagos fallidos y reservas caducadas.
- Despliegues graduales, con tests automáticos previos y vuelta atrás rápida.
- Sala de espera virtual para los eventos de mucha demanda.

## 7. Evolución prevista

- **Venta sin conexión en oficinas:** cada oficina recibiría un lote de entradas reservado, con hora de caducidad. Pasada esa hora deja de venderlo y la central puede liberarlo sin riesgo de vender dos veces.
- **Separar módulos** si su carga lo justifica.

## 8. Relación con el prototipo

El prototipo implementa el núcleo del sistema: la **reserva de entradas** a través de la API, con control de disponibilidad y protección ante peticiones repetidas. Trabaja con entrada general. Las butacas numeradas, el pago, la caducidad, la autenticación y los colaboradores quedan fuera de su alcance.
