namespace FinanceFlow.Presentation.ViewModels;

public record HelpFormula(string Name, string Formula);

public record HelpSection(
    string Title,
    string Description,
    IReadOnlyList<HelpFormula> Formulas,
    IReadOnlyList<string> Notes);

public class HelpViewModel
{
    public IReadOnlyList<HelpSection> Sections { get; }

    public HelpViewModel()
    {
        Sections =
        [
            new HelpSection(
                "¿Qué es FinanceFlow?",
                "FinanceFlow es un gestor de contabilidad que te permite registrar tus productos, controlar tus ventas " +
                "y simular el crecimiento de tu capital con interés compuesto. Toda la información se guarda en una " +
                "base de datos local PostgreSQL.",
                [],
                [
                    "Registra productos con su costo, precio de venta, categoría y stock disponible.",
                    "Lleva el control de las ventas por períodos (días, semanas, meses o años).",
                    "Simula escenarios de inversión con interés compuesto y aportes recurrentes.",
                    "Consulta un panel (Dashboard) con los indicadores principales de tu negocio."
                ]),

            new HelpSection(
                "Cómo funcionan las Ventas",
                "En la pestaña Productos registras cada producto con su costo unitario y su precio de venta. Luego, " +
                "en Ventas, para cada producto creas períodos donde indicas la cantidad esperada (tu meta) y la " +
                "cantidad real vendida. El sistema calcula los ingresos, los costos y las ganancias de cada período, " +
                "además de la pérdida por no alcanzar la meta esperada.",
                [
                    new HelpFormula("Ingreso Esperado", "Cantidad Esperada × Precio Unitario"),
                    new HelpFormula("Ingreso Real", "Cantidad Real × Precio Unitario"),
                    new HelpFormula("Costo del período", "Cantidad × Costo Unitario"),
                    new HelpFormula("Ganancia del período", "Ingreso Real - Costo Real"),
                    new HelpFormula("Pérdida por no vender", "(Cantidad Esperada - Cantidad Real) × Precio Unitario")
                ],
                [
                    "El margen de cada producto (Ganancia por Unidad) se calcula como Precio - Costo.",
                    "Una cantidad real menor a la esperada reduce tus ingresos y puede reflejar pérdidas.",
                    "Usa los filtros Desde / Hasta para consultar las ventas de un rango de fechas.",
                    "Puedes exportar el informe de ventas a CSV o PDF."
                ]),

            new HelpSection(
                "Cómo funciona la Simulación",
                "La simulación calcula cómo crece tu capital al aplicar una tasa de interés compuesto y aportes " +
                "recurrentes (por ejemplo, una contribución mensual). La tasa puede ser positiva (ganancia) o " +
                "negativa (pérdida), lo que te permite modelar escenarios realistas de inversión.",
                [
                    new HelpFormula("Interés del período", "Capital Inicial × (Tasa % ÷ 100)"),
                    new HelpFormula("Aporte del período", "Aporte recurrente (monto fijo)"),
                    new HelpFormula("Capital Final", "Capital Inicial + Interés + Aporte"),
                    new HelpFormula("Total Invertido", "Capital Inicial + Suma de todos los aportes"),
                    new HelpFormula("Ganancia Neta", "Capital Final - Total Invertido")
                ],
                [
                    "Si la tasa es negativa, el interés se resta del capital y el resultado puede ser una pérdida.",
                    "Con la opción Comparar puedes mostrar dos simulaciones en un mismo gráfico.",
                    "Los resultados se exportan a CSV o PDF desde la misma pestaña."
                ]),

            new HelpSection(
                "El Dashboard",
                "El panel principal resume la salud de tu negocio con los principales indicadores calculados a partir " +
                "de tus ventas.",
                [],
                [
                    "Ingresos Totales: suma de todos los ingresos reales de las ventas.",
                    "Ganancias Totales: ingresos reales menos costos reales de todas las ventas.",
                    "Mejor Producto: el producto que más ganancia generó.",
                    "Pérdidas por No Vender: dinero que dejaste de ganar por no alcanzar las cantidades esperadas, " +
                    "(Cantidad Esperada - Cantidad Real) × Precio Unitario.",
                    "Productos: cantidad de productos registrados en el sistema.",
                    "El gráfico muestra la evolución de los ingresos y las ganancias reales por período."
                ]),

            new HelpSection(
                "Configuración",
                "Personaliza la aplicación según tus necesidades: tema visual, moneda base y respaldo de datos.",
                [],
                [
                    "Tema: elige un color principal y el modo claro u oscuro.",
                    "Moneda: selecciona la moneda base (CUP, USD o EUR) y las tasas de conversión. Los importes se " +
                    "guardan en CUP y se muestran convertidos.",
                    "Respaldo: crea una copia de seguridad (SQL dump) de toda la base de datos en el archivo que elijas."
                ])
        ];
    }
}
