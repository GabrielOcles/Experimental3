using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace BibliotecaApp
{
    // Modelo
    public class Book
    {
        public string Code { get; set; }           // Llave única (mapa)
        public string Title { get; set; }
        public string Author { get; set; }
        public string Category { get; set; }

        public override string ToString() =>
            $"[{Code}] \"{Title}\" — {Author} — {Category}";
    }

    public class Library
    {
        // Mapa: Código -> Libro
        private readonly Dictionary<string, Book> _books = new(StringComparer.OrdinalIgnoreCase);

        // Conjuntos para evitar duplicados y para reportería rápida
        private readonly HashSet<string> _authors = new(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _categories = new(StringComparer.OrdinalIgnoreCase);

        // Inserción O(1) promedio
        public bool AddBook(Book b, out string message)
        {
            Normalize(b);
            if (_books.ContainsKey(b.Code))
            {
                message = "El código ya existe. No se agregó el libro.";
                return false;
            }
            _books[b.Code] = b;
            _authors.Add(b.Author);
            _categories.Add(b.Category);
            message = "Libro agregado correctamente.";
            return true;
        }

        // Búsqueda O(1) promedio
        public bool TryGet(string code, out Book? book)
        {
            return _books.TryGetValue(code, out book);
        }

        // Eliminación O(1) promedio
        public bool Remove(string code, out string message)
        {
            if (!_books.Remove(code))
            {
                message = "No se encontró el libro a eliminar.";
                return false;
            }
            // Recalcular conjuntos (coste O(n) cuando hay baja; aceptable para práctica)
            RebuildSets();
            message = "Libro eliminado correctamente.";
            return true;
        }

        // Modificación O(1) promedio (actualiza por código)
        public bool Update(string code, string? newTitle, string? newAuthor, string? newCategory, out string message)
        {
            if (!_books.TryGetValue(code, out var book))
            {
                message = "No se encontró el libro a actualizar.";
                return false;
            }

            if (!string.IsNullOrWhiteSpace(newTitle)) book.Title = newTitle.Trim();
            if (!string.IsNullOrWhiteSpace(newAuthor)) book.Author = newAuthor.Trim();
            if (!string.IsNullOrWhiteSpace(newCategory)) book.Category = newCategory.Trim();

            _books[code] = book; // asegura persistencia de cambios
            RebuildSets();       // mantiene consistencia de conjuntos
            message = "Libro actualizado correctamente.";
            return true;
        }

        // Listado total O(n)
        public IEnumerable<Book> ListAll() => _books.Values.OrderBy(b => b.Code);

        // Filtro por autor O(n) con proyección
        public IEnumerable<Book> ListByAuthor(string author) =>
            _books.Values.Where(b => b.Author.Equals(author.Trim(), StringComparison.OrdinalIgnoreCase));

        // Filtro por categoría O(n)
        public IEnumerable<Book> ListByCategory(string category) =>
            _books.Values.Where(b => b.Category.Equals(category.Trim(), StringComparison.OrdinalIgnoreCase));

        // Estadísticas
        public int CountBooks() => _books.Count;
        public int CountAuthors() => _authors.Count;
        public int CountCategories() => _categories.Count;

        public IEnumerable<(string Category, int Count)> CountByCategory() =>
            _books.Values
                  .GroupBy(b => b.Category, StringComparer.OrdinalIgnoreCase)
                  .Select(g => (g.Key, g.Count()))
                  .OrderByDescending(t => t.Item2);

        // Medición de tiempos demostrativa
        public void Benchmark(int n)
        {
            var sw = new Stopwatch();

            // Inserciones
            sw.Start();
            for (int i = 0; i < n; i++)
            {
                var code = $"BK{i:000000}";
                _books[code] = new Book
                {
                    Code = code,
                    Title = $"Título {i}",
                    Author = $"Autor {i % 50}",
                    Category = $"Categoria {i % 10}"
                };
            }
            sw.Stop();
            Console.WriteLine($"[Benchmark] Inserción de {n} libros: {sw.ElapsedMilliseconds} ms");

            RebuildSets(); // mantener consistencia

            // Búsquedas
            sw.Restart();
            int hits = 0;
            for (int i = 0; i < n; i++)
            {
                var code = $"BK{i:000000}";
                if (_books.ContainsKey(code)) hits++;
            }
            sw.Stop();
            Console.WriteLine($"[Benchmark] Búsqueda de {n} llaves: {sw.ElapsedMilliseconds} ms (aciertos={hits})");

            // Eliminaciones
            sw.Restart();
            for (int i = 0; i < n; i++)
            {
                var code = $"BK{i:000000}";
                _books.Remove(code);
            }
            sw.Stop();
            Console.WriteLine($"[Benchmark] Eliminación de {n} llaves: {sw.ElapsedMilliseconds} ms");

            RebuildSets();
        }

        private void Normalize(Book b)
        {
            b.Code = b.Code.Trim();
            b.Title = b.Title.Trim();
            b.Author = b.Author.Trim();
            b.Category = b.Category.Trim();
        }

        private void RebuildSets()
        {
            _authors.Clear();
            _categories.Clear();
            foreach (var b in _books.Values)
            {
                _authors.Add(b.Author);
                _categories.Add(b.Category);
            }
        }
    }

    class Program
    {
        static void Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            var library = new Library();

            while (true)
            {
                ShowMenu();
                Console.Write("> ");
                var input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input)) continue;

                switch (input.Trim())
                {
                    case "1":
                        AddBookFlow(library);
                        break;
                    case "2":
                        UpdateBookFlow(library);
                        break;
                    case "3":
                        RemoveBookFlow(library);
                        break;
                    case "4":
                        FindBookFlow(library);
                        break;
                    case "5":
                        ListAllFlow(library);
                        break;
                    case "6":
                        ListByAuthorFlow(library);
                        break;
                    case "7":
                        ListByCategoryFlow(library);
                        break;
                    case "8":
                        StatsFlow(library);
                        break;
                    case "9":
                        BenchmarkFlow(library);
                        break;
                    case "0":
                        Console.WriteLine("Saliendo…");
                        return;
                    default:
                        Console.WriteLine("Opción no válida.");
                        break;
                }

                Console.WriteLine("\nPresiona ENTER para continuar…");
                Console.ReadLine();
            }
        }

        static void ShowMenu()
        {
            Console.Clear();
            Console.WriteLine("===== BIBLIOTECA — CONJUNTOS Y MAPAS =====");
            Console.WriteLine("1) Agregar libro");
            Console.WriteLine("2) Modificar libro");
            Console.WriteLine("3) Eliminar libro");
            Console.WriteLine("4) Buscar libro por Código");
            Console.WriteLine("5) Listar todos los libros");
            Console.WriteLine("6) Listar libros por Autor");
            Console.WriteLine("7) Listar libros por Categoría");
            Console.WriteLine("8) Estadísticas");
            Console.WriteLine("9) Benchmark (demostración de tiempos)");
            Console.WriteLine("0) Salir");
            Console.WriteLine("==========================================");
        }

        static void AddBookFlow(Library lib)
        {
            var b = new Book
            {
                Code = Read("Código (único): "),
                Title = Read("Título: "),
                Author = Read("Autor: "),
                Category = Read("Categoría: ")
            };
            if (lib.AddBook(b, out var msg)) Console.WriteLine(msg);
            else Console.WriteLine(msg);
        }

        static void UpdateBookFlow(Library lib)
        {
            var code = Read("Código del libro a modificar: ");
            var title = Read("Nuevo título (ENTER para omitir): ", allowEmpty: true);
            var author = Read("Nuevo autor (ENTER para omitir): ", allowEmpty: true);
            var category = Read("Nueva categoría (ENTER para omitir): ", allowEmpty: true);

            if (lib.Update(code, title, author, category, out var msg)) Console.WriteLine(msg);
            else Console.WriteLine(msg);
        }

        static void RemoveBookFlow(Library lib)
        {
            var code = Read("Código a eliminar: ");
            if (lib.Remove(code, out var msg)) Console.WriteLine(msg);
            else Console.WriteLine(msg);
        }

        static void FindBookFlow(Library lib)
        {
            var code = Read("Código a buscar: ");
            if (lib.TryGet(code, out var book) && book != null)
                Console.WriteLine(book);
            else
                Console.WriteLine("No se encontró el libro.");
        }

        static void ListAllFlow(Library lib)
        {
            var items = lib.ListAll().ToList();
            if (items.Count == 0) { Console.WriteLine("No hay libros registrados."); return; }
            Console.WriteLine($"Total: {items.Count}");
            foreach (var b in items) Console.WriteLine(b);
        }

        static void ListByAuthorFlow(Library lib)
        {
            var author = Read("Autor: ");
            var items = lib.ListByAuthor(author).ToList();
            if (items.Count == 0) { Console.WriteLine("Sin resultados."); return; }
            foreach (var b in items) Console.WriteLine(b);
        }

        static void ListByCategoryFlow(Library lib)
        {
            var cat = Read("Categoría: ");
            var items = lib.ListByCategory(cat).ToList();
            if (items.Count == 0) { Console.WriteLine("Sin resultados."); return; }
            foreach (var b in items) Console.WriteLine(b);
        }

        static void StatsFlow(Library lib)
        {
            Console.WriteLine($"Libros: {lib.CountBooks()}");
            Console.WriteLine($"Autores únicos: {lib.CountAuthors()}");
            Console.WriteLine($"Categorías únicas: {lib.CountCategories()}");
            Console.WriteLine("\nConteo por categoría:");
            foreach (var (cat, count) in lib.CountByCategory())
                Console.WriteLine($"- {cat}: {count}");
        }

        static void BenchmarkFlow(Library lib)
        {
            var nStr = Read("Cantidad de elementos para prueba (ej. 10000): ");
            if (int.TryParse(nStr, out int n) && n > 0)
                lib.Benchmark(n);
            else
                Console.WriteLine("Valor inválido.");
        }

        static string Read(string label, bool allowEmpty = false)
        {
            Console.Write(label);
            var s = Console.ReadLine() ?? "";
            while (!allowEmpty && string.IsNullOrWhiteSpace(s))
            {
                Console.Write("Valor requerido. Intenta de nuevo: ");
                s = Console.ReadLine() ?? "";
            }
            return s;
        }
    }
}