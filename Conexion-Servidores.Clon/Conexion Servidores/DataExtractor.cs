using System;
using System.Collections.Generic;
using System.Data;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Xml.Linq;
using System.Text.Json;

namespace ConexionServidores
{
    /// <summary>
    /// Clase auxiliar para ordenamiento de datos usando Bubble Sort y Quick Sort.
    /// </summary>
    public class OrdenadorProductos
    {
        /// <summary>
        /// Ordena productos usando Bubble Sort (ascendente o descendente).
        /// Complejidad: O(n²) - Mejor para listas pequeñas
        /// </summary>
        public static List<ProductoPrimordial> OrdenarBubbleSort(
            List<ProductoPrimordial> productos, 
            string campo, 
            bool ascendente = true)
        {
            var resultado = new List<ProductoPrimordial>(productos);
            int n = resultado.Count;

            for (int i = 0; i < n - 1; i++)
            {
                bool cambio = false;

                for (int j = 0; j < n - i - 1; j++)
                {
                    int comparacion = CompararProductos(resultado[j], resultado[j + 1], campo);

                    // ? Cambiar orden según si es ascendente o descendente
                    if ((ascendente && comparacion > 0) || (!ascendente && comparacion < 0))
                    {
                        // Intercambiar
                        var temp = resultado[j];
                        resultado[j] = resultado[j + 1];
                        resultado[j + 1] = temp;
                        cambio = true;
                    }
                }

                // ? Optimización: Si no hay cambios, la lista ya está ordenada
                if (!cambio)
                    break;
            }

            return resultado;
        }

        /// <summary>
        /// Ordena productos usando Quick Sort (ascendente o descendente).
        /// Complejidad: O(n log n) - Mejor para listas grandes
        /// </summary>
        public static List<ProductoPrimordial> OrdenarQuickSort(
            List<ProductoPrimordial> productos, 
            string campo, 
            bool ascendente = true)
        {
            var resultado = new List<ProductoPrimordial>(productos);
            
            if (resultado.Count <= 1)
                return resultado;

            QuickSortInterno(resultado, 0, resultado.Count - 1, campo, ascendente);
            return resultado;
        }

        /// <summary>
        /// Implementación recursiva interna de Quick Sort.
        /// </summary>
        private static void QuickSortInterno(
            List<ProductoPrimordial> productos, 
            int inicio, 
            int fin, 
            string campo, 
            bool ascendente)
        {
            if (inicio < fin)
            {
                // ? Particionar y obtener pivote
                int pivote = Particionar(productos, inicio, fin, campo, ascendente);

                // ? Ordenar recursivamente las dos mitades
                QuickSortInterno(productos, inicio, pivote - 1, campo, ascendente);
                QuickSortInterno(productos, pivote + 1, fin, campo, ascendente);
            }
        }

        /// <summary>
        /// Particiona la lista alrededor de un pivote (último elemento).
        /// </summary>
        private static int Particionar(
            List<ProductoPrimordial> productos, 
            int inicio, 
            int fin, 
            string campo, 
            bool ascendente)
        {
            var pivote = productos[fin];
            int i = inicio - 1;

            for (int j = inicio; j < fin; j++)
            {
                int comparacion = CompararProductos(productos[j], pivote, campo);

                // ? Comparar según orden ascendente/descendente
                if ((ascendente && comparacion < 0) || (!ascendente && comparacion > 0))
                {
                    i++;
                    // Intercambiar
                    var temp = productos[i];
                    productos[i] = productos[j];
                    productos[j] = temp;
                }
            }

            // ? Colocar pivote en su posición final
            var tempPivote = productos[i + 1];
            productos[i + 1] = productos[fin];
            productos[fin] = tempPivote;

            return i + 1;
        }

        /// <summary>
        /// Compara dos productos según un campo específico.
        /// Retorna: < 0 (a < b), 0 (a == b), > 0 (a > b)
        /// </summary>
        private static int CompararProductos(ProductoPrimordial a, ProductoPrimordial b, string campo)
        {
            return campo.ToLower() switch
            {
                "id" => CompararStrings(a.Id, b.Id),
                "nombre" => CompararStrings(a.Nombre, b.Nombre),
                "categoria" => CompararStrings(a.Categoria, b.Categoria),
                "valor" => a.Valor.CompareTo(b.Valor),
                "cantidad" => a.Cantidad.CompareTo(b.Cantidad),
                "preciounitario" => a.PrecioUnitario.CompareTo(b.PrecioUnitario),
                _ => 0
            };
        }

        /// <summary>
        /// Compara dos strings de forma segura (maneja nulls).
        /// </summary>
        private static int CompararStrings(string a, string b)
        {
            if (string.IsNullOrEmpty(a) && string.IsNullOrEmpty(b))
                return 0;
            if (string.IsNullOrEmpty(a))
                return -1;
            if (string.IsNullOrEmpty(b))
                return 1;

            return string.Compare(a, b, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Ordena productos por múltiples campos (secundario).
        /// </summary>
        public static List<ProductoPrimordial> OrdenarMultipleCampos(
            List<ProductoPrimordial> productos,
            List<(string Campo, bool Ascendente)> criterios,
            string algoritmo = "quicksort")
        {
            var resultado = new List<ProductoPrimordial>(productos);

            // ? Aplicar ordenamiento por cada criterio en orden inverso
            for (int i = criterios.Count - 1; i >= 0; i--)
            {
                var (campo, ascendente) = criterios[i];

                resultado = algoritmo.ToLower() == "bubblesort" 
                    ? OrdenarBubbleSort(resultado, campo, ascendente)
                    : OrdenarQuickSort(resultado, campo, ascendente);
            }

            return resultado;
        }
    }

    /// <summary>
    /// Clase que extrae información primordial de los datos cargados (id, nombre, categoría, valor, cantidad, precioUnitario).
    /// Normaliza campos independientemente de la fuente de datos con sinónimos adaptados.
    /// </summary>
    public class DataExtractor
    {
        private DataTable _dataTable;
        private Dictionary<string, string> _mapeoColumnas;

        public DataExtractor()
        {
            _mapeoColumnas = new Dictionary<string, string>();
        }

        /// <summary>
        /// Configura el extractor con un DataTable y detecta automáticamente los campos primordiales.
        /// </summary>
        public void ConfigurarConDataTable(DataTable dataTable)
        {
            _dataTable = dataTable ?? throw new ArgumentNullException(nameof(dataTable));
            DetectarColumnasAutomaticamente();
        }

        /// <summary>
        /// Detecta automáticamente las columnas que corresponden a id, nombre, categoría, valor, cantidad y precioUnitario.
        /// </summary>
        private void DetectarColumnasAutomaticamente()
        {
            _mapeoColumnas.Clear();

            var nombresColumnas = _dataTable.Columns.Cast<DataColumn>()
                .Select(c => c.ColumnName.ToLower())
                .ToList();

            // Detectar ID
            var columnasId = EncontrarColumnasPorSinonimos(nombresColumnas, new[] 
            { 
                "id", "id_venta", "venta", "identificador", "codigo", "code" 
            });
            if (columnasId.Count > 0)
            {
                _mapeoColumnas["id"] = ObtenerNombreOriginal(columnasId[0]);
            }

            // Detectar Nombre
            var columnasNombre = EncontrarColumnasPorSinonimos(nombresColumnas, new[] 
            { 
                "nombre", "nombre_producto", "producto", "titulo", "title", "name", "descripcion", "description" 
            });
            if (columnasNombre.Count > 0)
            {
                _mapeoColumnas["nombre"] = ObtenerNombreOriginal(columnasNombre[0]);
            }

            // Detectar Categoría
            var columnasCategoria = EncontrarColumnasPorSinonimos(nombresColumnas, new[] 
            { 
                "categoria", "categoria_producto", "category", "grupo", "tipo", "type", "clase", "class" 
            });
            if (columnasCategoria.Count > 0)
            {
                _mapeoColumnas["categoria"] = ObtenerNombreOriginal(columnasCategoria[0]);
            }

            // Detectar Cantidad
            var columnasCantidad = EncontrarColumnasPorSinonimos(nombresColumnas, new[] 
            { 
                "cantidad", "qty", "quantity", "unidades" 
            });
            if (columnasCantidad.Count > 0)
            {
                _mapeoColumnas["cantidad"] = ObtenerNombreOriginal(columnasCantidad[0]);
            }

            // Detectar Precio Unitario
            var columnasPrecioUnitario = EncontrarColumnasPorSinonimos(nombresColumnas, new[] 
            { 
                "precio_unitario", "preciounitario", "precio_unit", "preciou", "unit_price", "unitprice", "precio" 
            });
            if (columnasPrecioUnitario.Count > 0)
            {
                _mapeoColumnas["preciounitario"] = ObtenerNombreOriginal(columnasPrecioUnitario[0]);
            }

            // Detectar Valor
            var columnasValor = EncontrarColumnasPorSinonimos(nombresColumnas, new[] 
            { 
                "total", "total_venta", "precio_unitario", "precio", "valor", "value", "amount" 
            });
            if (columnasValor.Count > 0)
            {
                _mapeoColumnas["valor"] = ObtenerNombreOriginal(columnasValor[0]);
            }

            MostrarResultadosDeteccion();
        }

        /// <summary>
        /// Encuentra columnas que coincidan con alguno de los sinónimos proporcionados.
        /// </summary>
        private List<string> EncontrarColumnasPorSinonimos(List<string> columnas, string[] sinonimos)
        {
            var resultado = new List<string>();

            foreach (var sinonimo in sinonimos)
            {
                var encontrada = columnas.FirstOrDefault(c => c == sinonimo);
                if (encontrada != null)
                {
                    resultado.Add(encontrada);
                    break;
                }
            }

            if (resultado.Count == 0)
            {
                foreach (var sinonimo in sinonimos)
                {
                    var encontrada = columnas.FirstOrDefault(c => c.Contains(sinonimo));
                    if (encontrada != null)
                    {
                        resultado.Add(encontrada);
                        break;
                    }
                }
            }

            return resultado;
        }

        /// <summary>
        /// Obtiene el nombre original de la columna en el DataTable.
        /// </summary>
        private string ObtenerNombreOriginal(string nombreMinuscula)
        {
            return _dataTable.Columns.Cast<DataColumn>()
                .FirstOrDefault(c => c.ColumnName.ToLower() == nombreMinuscula)
                ?.ColumnName ?? nombreMinuscula;
        }

        /// <summary>
        /// Muestra los resultados de la detección automática en consola.
        /// </summary>
        private void MostrarResultadosDeteccion()
        {
            Console.WriteLine("\n??????????????????????????????????????????");
            Console.WriteLine("?  DETECCIÓN DE CAMPOS PRIMORDIALES      ?");
            Console.WriteLine("??????????????????????????????????????????\n");

            if (_mapeoColumnas.Count == 0)
            {
                Console.WriteLine("? No se detectaron campos primordiales.");
                Console.WriteLine("Columnas disponibles en el DataTable:");
                for (int i = 0; i < _dataTable.Columns.Count; i++)
                {
                    Console.WriteLine($"  {i + 1}. {_dataTable.Columns[i].ColumnName}");
                }
            }
            else
            {
                foreach (var mapeo in _mapeoColumnas)
                {
                    Console.WriteLine($"? {mapeo.Key.ToUpper()} ? '{mapeo.Value}'");
                }
            }

            Console.WriteLine();
        }

        /// <summary>
        /// Permite mapear manualmente un campo estándar a una columna específica.
        /// </summary>
        public void MapearColumnaPersonalizada(string campoEstandar, string nombreColumnaReal)
        {
            if (!_dataTable.Columns.Contains(nombreColumnaReal))
                throw new ArgumentException($"La columna '{nombreColumnaReal}' no existe en el DataTable.");

            _mapeoColumnas[campoEstandar.ToLower()] = nombreColumnaReal;
            Console.WriteLine($"? Mapeo personalizado: {campoEstandar} ? {nombreColumnaReal}");
        }

        /// <summary>
        /// Extrae los datos primordiales del DataTable.
        /// </summary>
        public List<ProductoPrimordial> ExtraerDatos()
        {
            if (_dataTable == null)
                throw new InvalidOperationException("El DataTable no ha sido configurado. Debe llamar a ConfigurarConDataTable() primero.");

            var productos = new List<ProductoPrimordial>();

            foreach (DataRow row in _dataTable.Rows)
            {
                var producto = new ProductoPrimordial();

                if (_mapeoColumnas.TryGetValue("id", out string columnaId))
                    producto.Id = row[columnaId]?.ToString();

                if (_mapeoColumnas.TryGetValue("nombre", out string columnaNombre))
                    producto.Nombre = row[columnaNombre]?.ToString();

                if (_mapeoColumnas.TryGetValue("categoria", out string columnaCategoria))
                    producto.Categoria = row[columnaCategoria]?.ToString();

                if (_mapeoColumnas.TryGetValue("valor", out string columnaValor))
                {
                    if (decimal.TryParse(row[columnaValor]?.ToString(), out decimal valorNumerico))
                        producto.Valor = valorNumerico;
                    else
                        producto.Valor = 0;
                }

                if (_mapeoColumnas.TryGetValue("cantidad", out string columnaCantidad))
                {
                    if (int.TryParse(row[columnaCantidad]?.ToString(), out int cantidadNumerica))
                        producto.Cantidad = cantidadNumerica;
                    else
                        producto.Cantidad = 0;
                }

                if (_mapeoColumnas.TryGetValue("preciounitario", out string columnaPrecioUnitario))
                {
                    if (decimal.TryParse(row[columnaPrecioUnitario]?.ToString(), out decimal precioUnitarioNumerico))
                        producto.PrecioUnitario = precioUnitarioNumerico;
                    else
                        producto.PrecioUnitario = 0;
                }

                if (!string.IsNullOrEmpty(producto.Id) || !string.IsNullOrEmpty(producto.Nombre))
                {
                    productos.Add(producto);
                }
            }

            return productos;
        }

        /// <summary>
        /// Extrae datos primordiales desde una lista de objetos dinámicos (ExpandoObject).
        /// </summary>
        public List<ProductoPrimordial> ExtraerDatos(List<dynamic> datos)
        {
            if (datos == null || datos.Count == 0)
                throw new ArgumentException("La lista de datos no puede estar vacía.", nameof(datos));

            var productos = new List<ProductoPrimordial>();

            foreach (var item in datos)
            {
                var producto = new ProductoPrimordial();
                var propiedades = ((ExpandoObject)item).Cast<KeyValuePair<string, object>>().ToDictionary(p => p.Key, p => p.Value);

                // Buscar y asignar ID
                var claveId = EncontrarClaveEnDiccionario(propiedades, new[] { "id", "id_venta", "venta", "identificador", "codigo", "code" });
                if (claveId != null)
                    producto.Id = propiedades[claveId]?.ToString();

                // Buscar y asignar Nombre
                var claveNombre = EncontrarClaveEnDiccionario(propiedades, new[] { "nombre", "nombre_producto", "producto", "titulo", "title", "name", "descripcion", "description" });
                if (claveNombre != null)
                    producto.Nombre = propiedades[claveNombre]?.ToString();

                // Buscar y asignar Categoría
                var claveCategoria = EncontrarClaveEnDiccionario(propiedades, new[] { "categoria", "categoria_producto", "category", "grupo", "tipo", "type", "clase", "class" });
                if (claveCategoria != null)
                    producto.Categoria = propiedades[claveCategoria]?.ToString();

                // Buscar y asignar Cantidad
                var claveCantidad = EncontrarClaveEnDiccionario(propiedades, new[] { "cantidad", "qty", "quantity", "unidades" });
                if (claveCantidad != null)
                {
                    if (int.TryParse(propiedades[claveCantidad]?.ToString(), out int cantidadNumerica))
                        producto.Cantidad = cantidadNumerica;
                }

                // Buscar y asignar Precio Unitario
                var clavePrecioUnitario = EncontrarClaveEnDiccionario(propiedades, new[] { "precio_unitario", "preciounitario", "precio_unit", "preciou", "unit_price", "unitprice", "precio" });
                if (clavePrecioUnitario != null)
                {
                    if (decimal.TryParse(propiedades[clavePrecioUnitario]?.ToString(), out decimal precioUnitarioNumerico))
                        producto.PrecioUnitario = precioUnitarioNumerico;
                }

                // Buscar y asignar Valor
                var claveValor = EncontrarClaveEnDiccionario(propiedades, new[] { "total", "total_venta", "precio_unitario", "precio", "valor", "value", "amount" });
                if (claveValor != null)
                {
                    if (decimal.TryParse(propiedades[claveValor]?.ToString(), out decimal valorNumerico))
                        producto.Valor = valorNumerico;
                }

                // Solo agregar si tiene al menos un campo completo
                if (!string.IsNullOrEmpty(producto.Id) || !string.IsNullOrEmpty(producto.Nombre))
                {
                    productos.Add(producto);
                }
            }

            return productos;
        }

        /// <summary>
        /// Busca una clave en el diccionario que coincida con alguno de los términos proporcionados.
        /// Prioriza coincidencias exactas sobre coincidencias parciales.
        /// </summary>
        private string EncontrarClaveEnDiccionario(Dictionary<string, object> diccionario, string[] terminos)
        {
            // Primero buscar coincidencia exacta
            foreach (var termino in terminos)
            {
                var clave = diccionario.Keys.FirstOrDefault(k => k.ToLower() == termino);
                if (clave != null)
                    return clave;
            }

            // Luego buscar coincidencia parcial
            foreach (var termino in terminos)
            {
                var clave = diccionario.Keys.FirstOrDefault(k => k.ToLower().Contains(termino));
                if (clave != null)
                    return clave;
            }

            return null;
        }

        /// <summary>
        /// Obtiene el mapeo de columnas actual.
        /// </summary>
        public Dictionary<string, string> ObtenerMapeo()
        {
            return new Dictionary<string, string>(_mapeoColumnas);
        }

        /// <summary>
        /// Limpia el mapeo de columnas.
        /// </summary>
        public void LimpiarMapeo()
        {
            _mapeoColumnas.Clear();
        }

        /// <summary>
        /// Ordena los productos usando Bubble Sort.
        /// </summary>
        public List<ProductoPrimordial> OrdenarConBubbleSort(
            List<ProductoPrimordial> productos, 
            string campo, 
            bool ascendente = true)
        {
            return OrdenadorProductos.OrdenarBubbleSort(productos, campo, ascendente);
        }

        /// <summary>
        /// Ordena los productos usando Quick Sort.
        /// </summary>
        public List<ProductoPrimordial> OrdenarConQuickSort(
            List<ProductoPrimordial> productos, 
            string campo, 
            bool ascendente = true)
        {
            return OrdenadorProductos.OrdenarQuickSort(productos, campo, ascendente);
        }

        /// <summary>
        /// Ordena los productos por múltiples campos.
        /// </summary>
        public List<ProductoPrimordial> OrdenarPorMultiplesCampos(
            List<ProductoPrimordial> productos,
            List<(string Campo, bool Ascendente)> criterios,
            string algoritmo = "quicksort")
        {
            return OrdenadorProductos.OrdenarMultipleCampos(productos, criterios, algoritmo);
        }

        /// <summary>
        /// Muestra los datos primordiales en formato tabular en la consola.
        /// </summary>
        public void MostrarDatosPrimordiales(List<ProductoPrimordial> productos)
        {
            if (productos.Count == 0)
            {
                Console.WriteLine("\n? No hay datos para mostrar.");
                return;
            }

            Console.WriteLine("\n??????????????????????????????????????????????????????????????????????????????");
            Console.WriteLine($"?  DATOS PRIMORDIALES: {productos.Count} registros{new string(' ', 35 - productos.Count.ToString().Length)}?");
            Console.WriteLine("??????????????????????????????????????????????????????????????????????????????\n");

            const int anchoId = 12;
            const int anchoNombre = 22;
            const int anchoCategoria = 18;
            const int anchoValor = 11;
            const int anchoCantidad = 8;
            const int anchoPrecio = 11;

            Console.WriteLine($"{"ID",-anchoId} ? {"NOMBRE",-anchoNombre} ? {"CATEGORÍA",-anchoCategoria} ? {"VALOR",-anchoValor} ? {"CANT.",-anchoCantidad} ? {"P.UNIT.",-anchoPrecio}");
            Console.WriteLine(new string('?', anchoId + anchoNombre + anchoCategoria + anchoValor + anchoCantidad + anchoPrecio + 14));

            foreach (var producto in productos)
            {
                // Truncar textos largos
                string id = (producto.Id ?? "N/A").Length > anchoId ? (producto.Id ?? "N/A").Substring(0, anchoId - 2) + ".." : producto.Id ?? "N/A";
                string nombre = (producto.Nombre ?? "N/A").Length > anchoNombre ? (producto.Nombre ?? "N/A").Substring(0, anchoNombre - 2) + ".." : producto.Nombre ?? "N/A";
                string categoria = (producto.Categoria ?? "N/A").Length > anchoCategoria ? (producto.Categoria ?? "N/A").Substring(0, anchoCategoria - 2) + ".." : producto.Categoria ?? "N/A";
                string valor = producto.Valor > 0 ? $"${producto.Valor:F0}" : "N/A";
                string cantidad = producto.Cantidad > 0 ? producto.Cantidad.ToString() : "N/A";
                string precioUnitario = producto.PrecioUnitario > 0 ? $"${producto.PrecioUnitario:F0}" : "N/A";

                Console.WriteLine($"{id,-anchoId} ? {nombre,-anchoNombre} ? {categoria,-anchoCategoria} ? {valor,-anchoValor} ? {cantidad,-anchoCantidad} ? {precioUnitario,-anchoPrecio}");
            }

            Console.WriteLine();
        }

        /// <summary>
        /// Exporta los datos primordiales a un nuevo DataTable con orden consistente.
        /// </summary>
        public DataTable ExportarADataTable(List<ProductoPrimordial> productos)
        {
            var dataTable = new DataTable("DatosPrimordiales");

            // ? ORDEN CORRECTO Y CONSISTENTE
            dataTable.Columns.Add("ID", typeof(string));
            dataTable.Columns.Add("Nombre", typeof(string));
            dataTable.Columns.Add("Categoría", typeof(string));
            dataTable.Columns.Add("Valor", typeof(decimal));
            dataTable.Columns.Add("Cantidad", typeof(int));
            dataTable.Columns.Add("PrecioUnitario", typeof(decimal));

            foreach (var producto in productos)
            {
                // ? Agregar en el MISMO ORDEN que las columnas
                dataTable.Rows.Add(
                    producto.Id, 
                    producto.Nombre, 
                    producto.Categoria, 
                    producto.Valor, 
                    producto.Cantidad, 
                    producto.PrecioUnitario
                );
            }

            return dataTable;
        }

        /// <summary>
        /// Exporta los datos primordiales a un archivo CSV NUEVO con nombre único.
        /// </summary>
        public void ExportarACSV(List<ProductoPrimordial> productos, string rutaArchivo)
        {
            try
            {
                // ? Validación: Verificar que la ruta no esté vacía
                if (string.IsNullOrWhiteSpace(rutaArchivo))
                {
                    Console.WriteLine("\n? Error: La ruta del archivo no puede estar vacía.");
                    return;
                }

                // ? Convertir a ruta absoluta
                rutaArchivo = Path.GetFullPath(rutaArchivo);
                
                // ? Crear directorio si no existe
                string directorio = Path.GetDirectoryName(rutaArchivo);
                
                if (!Directory.Exists(directorio))
                {
                    Directory.CreateDirectory(directorio);
                }

                // ? GENERAR NOMBRE ÚNICO - No sobrescribir archivos existentes
                rutaArchivo = GenerarRutaUnica(rutaArchivo);

                using (var writer = new StreamWriter(rutaArchivo, false, Encoding.UTF8))
                {
                    // ? ORDEN CORRECTO: ID, Nombre, Categoría, Valor, Cantidad, Precio Unitario
                    writer.WriteLine("ID,Nombre,Categoría,Valor,Cantidad,Precio Unitario");

                    foreach (var producto in productos)
                    {
                        string fila = $"\"{producto.Id ?? ""}\"," +
                                     $"\"{producto.Nombre ?? ""}\"," +
                                     $"\"{producto.Categoria ?? ""}\"," +
                                     $"{producto.Valor:F2}," +
                                     $"{producto.Cantidad}," +
                                     $"{producto.PrecioUnitario:F2}";
                        writer.WriteLine(fila);
                    }
                }
                
                Console.WriteLine($"\n? Datos exportados correctamente a CSV: {rutaArchivo}");
                Console.WriteLine($"  Total de registros: {productos.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n? Error al exportar a CSV: {ex.Message}");
            }
        }

        /// <summary>
        /// Exporta los datos primordiales a un archivo JSON NUEVO con nombre único.
        /// </summary>
        public void ExportarAJSON(List<ProductoPrimordial> productos, string rutaArchivo)
        {
            try
            {
                // ? Validación: Verificar que la ruta no esté vacía
                if (string.IsNullOrWhiteSpace(rutaArchivo))
                {
                    Console.WriteLine("\n? Error: La ruta del archivo no puede estar vacía.");
                    return;
                }

                // ? Convertir a ruta absoluta
                rutaArchivo = Path.GetFullPath(rutaArchivo);
                
                // ? Crear directorio si no existe
                string directorio = Path.GetDirectoryName(rutaArchivo);
                
                if (!Directory.Exists(directorio))
                {
                    Directory.CreateDirectory(directorio);
                }

                // ? GENERAR NOMBRE ÚNICO - No sobrescribir archivos existentes
                rutaArchivo = GenerarRutaUnica(rutaArchivo);

                var opciones = new JsonSerializerOptions
                {
                    WriteIndented = true,
                    Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
                };

                // ? Serializar en orden consistente
                var productosOrdenados = productos.Select(p => new
                {
                    id = p.Id,
                    nombre = p.Nombre,
                    categoría = p.Categoria,
                    valor = p.Valor,
                    cantidad = p.Cantidad,
                    precioUnitario = p.PrecioUnitario
                }).ToList();

                var json = JsonSerializer.Serialize(productosOrdenados, opciones);
                File.WriteAllText(rutaArchivo, json, Encoding.UTF8);

                Console.WriteLine($"\n? Datos exportados correctamente a JSON: {rutaArchivo}");
                Console.WriteLine($"  Total de registros: {productos.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n? Error al exportar a JSON: {ex.Message}");
            }
        }

        /// <summary>
        /// Exporta los datos primordiales a un archivo XML NUEVO con nombre único.
        /// </summary>
        public void ExportarAXML(List<ProductoPrimordial> productos, string rutaArchivo)
        {
            try
            {
                // ? Validación: Verificar que la ruta no esté vacía
                if (string.IsNullOrWhiteSpace(rutaArchivo))
                {
                    Console.WriteLine("\n? Error: La ruta del archivo no puede estar vacía.");
                    return;
                }

                // ? Convertir a ruta absoluta
                rutaArchivo = Path.GetFullPath(rutaArchivo);
                
                // ? Crear directorio si no existe
                string directorio = Path.GetDirectoryName(rutaArchivo);
                
                if (!Directory.Exists(directorio))
                {
                    Directory.CreateDirectory(directorio);
                }

                // ? GENERAR NOMBRE ÚNICO - No sobrescribir archivos existentes
                rutaArchivo = GenerarRutaUnica(rutaArchivo);

                var raiz = new XElement("Productos");

                foreach (var producto in productos)
                {
                    // ? ORDEN CONSISTENTE: ID, Nombre, Categoría, Valor, Cantidad, PrecioUnitario
                    var elemento = new XElement("Producto",
                        new XElement("ID", producto.Id ?? ""),
                        new XElement("Nombre", producto.Nombre ?? ""),
                        new XElement("Categoría", producto.Categoria ?? ""),
                        new XElement("Valor", producto.Valor.ToString("F2")),
                        new XElement("Cantidad", producto.Cantidad),
                        new XElement("PrecioUnitario", producto.PrecioUnitario.ToString("F2"))
                    );
                    raiz.Add(elemento);
                }

                var documento = new XDocument(
                    new XDeclaration("1.0", "utf-8", "yes"),
                    raiz
                );

                documento.Save(rutaArchivo);
                
                Console.WriteLine($"\n? Datos exportados correctamente a XML: {rutaArchivo}");
                Console.WriteLine($"  Total de registros: {productos.Count}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"\n? Error al exportar a XML: {ex.Message}");
            }
        }

        /// <summary>
        /// Genera una ruta única para el archivo si ya existe.
        /// Ejemplo: datos.csv ? datos_1.csv ? datos_2.csv, etc.
        /// </summary>
        private static string GenerarRutaUnica(string rutaArchivo)
        {
            // ? Normalizar la ruta
            rutaArchivo = Path.GetFullPath(rutaArchivo);
            
            // ? Si el archivo no existe, usar la ruta tal cual
            if (!File.Exists(rutaArchivo))
            {
                return rutaArchivo;
            }

            // ? Si existe, generar nombre único con número
            string directorio = Path.GetDirectoryName(rutaArchivo);
            string nombreSinExtension = Path.GetFileNameWithoutExtension(rutaArchivo);
            string extension = Path.GetExtension(rutaArchivo);

            int contador = 1;
            string nuevoNombre;
            string nuevaRuta;

            do
            {
                nuevoNombre = $"{nombreSinExtension}_{contador}{extension}";
                nuevaRuta = Path.Combine(directorio, nuevoNombre);
                contador++;
            } while (File.Exists(nuevaRuta));

            return nuevaRuta;
        }
    }

    /// <summary>
    /// Clase que representa un producto con datos primordiales.
    /// </summary>
    public class ProductoPrimordial
    {
        public string Id { get; set; }
        public string Nombre { get; set; }
        public string Categoria { get; set; }
        public decimal Valor { get; set; }
        public int Cantidad { get; set; }
        public decimal PrecioUnitario { get; set; }

        public override string ToString()
        {
            return $"ID: {Id}, Nombre: {Nombre}, Categoría: {Categoria}, Valor: ${Valor:F2}, Cantidad: {Cantidad}, P.Unitario: ${PrecioUnitario:F2}";
        }
    }
}