using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Net;

namespace CarRentalSystem
{
    internal class WebAPIServer
    {
        private HttpListener listener;
        private FileHandler fileHandler;
        private RentalManager rentalManager;
        private MaintenanceManager maintenanceManager;
        private bool isRunning;

        public WebAPIServer(FileHandler fh, RentalManager rm, MaintenanceManager mm)
        {
            this.fileHandler = fh;
            this.rentalManager = rm;
            this.maintenanceManager = mm;
            this.listener = new HttpListener();
        }

        public void Start()
        {
            listener.Prefixes.Add("http://localhost:8080/");
            listener.Start();
            isRunning = true;

            Console.ForegroundColor = ConsoleColor.Green;
            Console.WriteLine("\n╔════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║              WEB SERVER STARTED                                ║");
            Console.WriteLine("╚════════════════════════════════════════════════════════════════╝");
            Console.WriteLine("\n  🌐 Open your browser and go to:");
            Console.WriteLine("  http://localhost:8080");
            Console.WriteLine("\n  Press Enter to stop the server\n");
            Console.ResetColor();

            Thread serverThread = new Thread(HandleRequests);
            serverThread.IsBackground = true;
            serverThread.Start();
        }

        private void HandleRequests()
        {
            while (isRunning)
            {
                try
                {
                    HttpListenerContext context = listener.GetContext();
                    HttpListenerRequest request = context.Request;
                    HttpListenerResponse response = context.Response;

                    // CORS
                    response.AddHeader("Access-Control-Allow-Origin", "*");
                    response.AddHeader("Access-Control-Allow-Methods", "GET, POST, PUT, DELETE, OPTIONS");
                    response.AddHeader("Access-Control-Allow-Headers", "Content-Type");

                    if (request.HttpMethod == "OPTIONS")
                    {
                        response.StatusCode = 200;
                        response.Close();
                        continue;
                    }

                    string responseString = "";
                    string url = request.Url.AbsolutePath;

                    // ── Static page ──
                    if (url == "/" || url == "/index.html")
                    {
                        responseString = GetWebPage();
                        response.ContentType = "text/html";
                    }
                    // ── GET endpoints ──
                    else if (url == "/api/cars" && request.HttpMethod == "GET")
                    { responseString = GetCarsJSON(); response.ContentType = "application/json"; }
                    else if (url == "/api/customers" && request.HttpMethod == "GET")
                    { responseString = GetCustomersJSON(); response.ContentType = "application/json"; }
                    else if (url == "/api/agents" && request.HttpMethod == "GET")
                    { responseString = GetAgentsJSON(); response.ContentType = "application/json"; }
                    else if (url == "/api/rentals" && request.HttpMethod == "GET")
                    { responseString = GetRentalsJSON(); response.ContentType = "application/json"; }
                    else if (url == "/api/maintenance" && request.HttpMethod == "GET")
                    { responseString = GetMaintenanceJSON(); response.ContentType = "application/json"; }
                    // ── POST endpoints ──
                    else if (url == "/api/login/customer" && request.HttpMethod == "POST")
                    { responseString = LoginCustomer(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/login/agent" && request.HttpMethod == "POST")
                    { responseString = LoginAgent(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/register" && request.HttpMethod == "POST")
                    { responseString = RegisterCustomer(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/rent" && request.HttpMethod == "POST")
                    { responseString = RentCar(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/return" && request.HttpMethod == "POST")
                    { responseString = ReturnCar(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/addcar" && request.HttpMethod == "POST")
                    { responseString = AddCar(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/removecar" && request.HttpMethod == "POST")
                    { responseString = RemoveCar(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/addmaintenance" && request.HttpMethod == "POST")
                    { responseString = AddMaintenance(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/completemaintenance" && request.HttpMethod == "POST")
                    { responseString = CompleteMaintenance(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else if (url == "/api/saverevenue" && request.HttpMethod == "POST")
                    { responseString = SaveRevenue(GetRequestBody(request)); response.ContentType = "application/json"; }
                    else
                    {
                        response.StatusCode = 404;
                        responseString = "{\"error\":\"Not Found\"}";
                        response.ContentType = "application/json";
                    }

                    byte[] buffer = Encoding.UTF8.GetBytes(responseString);
                    response.ContentLength64 = buffer.Length;
                    response.OutputStream.Write(buffer, 0, buffer.Length);
                    response.Close();
                }
                catch (Exception ex)
                {
                    if (isRunning)
                        Console.WriteLine("Server error: " + ex.Message);
                }
            }
        }

        // ── Helpers ────────────────────────────────────────────────────
        private string GetRequestBody(HttpListenerRequest request)
        {
            using (StreamReader reader = new StreamReader(request.InputStream, request.ContentEncoding))
                return reader.ReadToEnd();
        }

        private string GetWebPage()
        {
            string htmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "index.html");
            return File.Exists(htmlPath)
                ? File.ReadAllText(htmlPath)
                : "<h1>Place index.html in the same folder as the executable.</h1>";
        }

        private string EscapeJson(string s)
        {
            if (s == null) return "";
            return s.Replace("\\", "\\\\").Replace("\"", "\\\"")
                    .Replace("\n", "\\n").Replace("\r", "\\r").Replace("\t", "\\t");
        }

        // ── GET: Cars ──────────────────────────────────────────────────
        private string GetCarsJSON()
        {
            rentalManager.ReloadData();
            List<Car> cars = rentalManager.GetAllCars();
            StringBuilder json = new StringBuilder("[");
            for (int i = 0; i < cars.Count; i++)
            {
                Car c = cars[i];
                json.Append("{");
                json.Append($"\"id\":\"{EscapeJson(c.GetCarID())}\",");
                json.Append($"\"model\":\"{EscapeJson(c.GetModel())}\",");
                json.Append($"\"category\":\"{EscapeJson(c.GetCategory())}\",");
                json.Append($"\"fuel\":\"{EscapeJson(c.GetFuelType())}\",");
                json.Append($"\"rate\":{c.GetHourlyRate()},");
                json.Append($"\"status\":\"{EscapeJson(c.GetStatus())}\"");
                json.Append("}");
                if (i < cars.Count - 1) json.Append(",");
            }
            json.Append("]");
            return json.ToString();
        }

        // ── GET: Customers ──────────────────────────────────────────────
        private string GetCustomersJSON()
        {
            List<Customer> customers = fileHandler.ReadCustomers();
            StringBuilder json = new StringBuilder("[");
            for (int i = 0; i < customers.Count; i++)
            {
                Customer c = customers[i];
                json.Append("{");
                json.Append($"\"id\":\"{EscapeJson(c.GetCustomerID())}\",");
                json.Append($"\"name\":\"{EscapeJson(c.GetName())}\"");
                json.Append("}");
                if (i < customers.Count - 1) json.Append(",");
            }
            json.Append("]");
            return json.ToString();
        }

        // ── GET: Agents ─────────────────────────────────────────────────
        private string GetAgentsJSON()
        {
            List<CompanyAgent> agents = fileHandler.ReadAgents();
            StringBuilder json = new StringBuilder("[");
            for (int i = 0; i < agents.Count; i++)
            {
                CompanyAgent a = agents[i];
                json.Append("{");
                json.Append($"\"id\":\"{EscapeJson(a.GetAgentID())}\",");
                json.Append($"\"name\":\"{EscapeJson(a.GetName())}\"");
                json.Append("}");
                if (i < agents.Count - 1) json.Append(",");
            }
            json.Append("]");
            return json.ToString();
        }

        // ── GET: Rentals ────────────────────────────────────────────────
        private string GetRentalsJSON()
        {
            List<Rental> rentals = fileHandler.ReadRentals();
            StringBuilder json = new StringBuilder("[");
            for (int i = 0; i < rentals.Count; i++)
            {
                Rental r = rentals[i];
                json.Append("{");
                json.Append($"\"id\":\"{EscapeJson(r.GetRentalID())}\",");
                json.Append($"\"customerId\":\"{EscapeJson(r.GetCustomerID())}\",");
                json.Append($"\"carId\":\"{EscapeJson(r.GetCarID())}\",");
                json.Append($"\"driverName\":\"{EscapeJson(r.GetDriverName())}\",");
                json.Append($"\"startDate\":\"{r.GetRentalStartTime():yyyy-MM-dd}\",");
                json.Append($"\"hours\":{r.GetEstimatedHours()},");
                json.Append($"\"cost\":{r.GetTotalCost()},");
                json.Append($"\"status\":\"{EscapeJson(r.GetStatus())}\"");
                json.Append("}");
                if (i < rentals.Count - 1) json.Append(",");
            }
            json.Append("]");
            return json.ToString();
        }

        // ── GET: Maintenance ────────────────────────────────────────────
        private string GetMaintenanceJSON()
        {
            maintenanceManager.ReloadData();
            List<Maintenance> list = maintenanceManager.GetAllMaintenance();
            StringBuilder json = new StringBuilder("[");
            for (int i = 0; i < list.Count; i++)
            {
                Maintenance m = list[i];
                json.Append("{");
                json.Append($"\"id\":\"{EscapeJson(m.GetMaintenanceID())}\",");
                json.Append($"\"carId\":\"{EscapeJson(m.GetCarID())}\",");
                json.Append($"\"technicianName\":\"{EscapeJson(m.GetTechnicianName())}\",");
                json.Append($"\"date\":\"{m.GetMaintenanceDate():yyyy-MM-dd HH:mm}\",");
                json.Append($"\"description\":\"{EscapeJson(m.GetDescription())}\",");
                json.Append($"\"status\":\"{EscapeJson(m.GetStatus())}\"");
                json.Append("}");
                if (i < list.Count - 1) json.Append(",");
            }
            json.Append("]");
            return json.ToString();
        }

        // ── POST: Login Customer ────────────────────────────────────────
        private string LoginCustomer(string body)
        {
            string id = ExtractValue(body, "id");
            string password = ExtractValue(body, "password");
            foreach (Customer c in fileHandler.ReadCustomers())
            {
                if (c.GetCustomerID() == id && c.ValidatePassword(password))
                    return $"{{\"success\":true,\"name\":\"{EscapeJson(c.GetName())}\",\"id\":\"{EscapeJson(id)}\"}}";
            }
            return "{\"success\":false,\"message\":\"Invalid credentials\"}";
        }

        // ── POST: Login Agent ───────────────────────────────────────────
        private string LoginAgent(string body)
        {
            string id = ExtractValue(body, "id");
            string password = ExtractValue(body, "password");
            foreach (CompanyAgent a in fileHandler.ReadAgents())
            {
                if (a.GetAgentID() == id && a.ValidatePassword(password))
                    return $"{{\"success\":true,\"name\":\"{EscapeJson(a.GetName())}\",\"id\":\"{EscapeJson(id)}\"}}";
            }
            return "{\"success\":false,\"message\":\"Invalid credentials\"}";
        }

        // ── POST: Register ──────────────────────────────────────────────
        private string RegisterCustomer(string body)
        {
            string name = ExtractValue(body, "name");
            string password = ExtractValue(body, "password");

            if (string.IsNullOrWhiteSpace(name))
                return "{\"success\":false,\"message\":\"Name cannot be empty\"}";

            List<Customer> customers = fileHandler.ReadCustomers();

            // Check duplicate name
            foreach (Customer c in customers)
            {
                if (c.GetName().Equals(name, StringComparison.OrdinalIgnoreCase))
                    return "{\"success\":false,\"message\":\"A customer with this name already exists\"}";
            }

            string newId = "C" + (customers.Count + 1).ToString("D3");
            customers.Add(new Customer(newId, name, password));
            fileHandler.SaveCustomers(customers);
            return $"{{\"success\":true,\"id\":\"{newId}\"}}";
        }

        // ── POST: Rent Car ──────────────────────────────────────────────
        private string RentCar(string body)
        {
            string customerId = ExtractValue(body, "customerId");
            string carId = ExtractValue(body, "carId");
            string driverName = ExtractValue(body, "driverName");
            string hoursStr = ExtractValue(body, "hours");

            if (!int.TryParse(hoursStr, out int hours) || hours < 1)
                return "{\"success\":false,\"message\":\"Invalid number of hours\"}";

            if (rentalManager.IsDriverNameTaken(customerId, driverName))
                return "{\"success\":false,\"message\":\"Driver name already used in one of your bookings\"}";

            string rentalId;
            if (rentalManager.ConfirmBooking(customerId, carId, driverName, hours, out rentalId))
                return $"{{\"success\":true,\"rentalId\":\"{rentalId}\"}}";

            return "{\"success\":false,\"message\":\"Booking failed. Car may no longer be available.\"}";
        }

        // ── POST: Return Car ────────────────────────────────────────────
        private string ReturnCar(string body)
        {
            string carId = ExtractValue(body, "carId");
            string actualHoursStr = ExtractValue(body, "actualHours");

            if (!int.TryParse(actualHoursStr, out int actualHours) || actualHours < 1)
                return "{\"success\":false,\"message\":\"Invalid actual hours\"}";

            decimal finalCost, discount;
            string message;

            if (rentalManager.ProcessReturn(carId, actualHours, out finalCost, out discount, out message))
                return $"{{\"success\":true,\"finalCost\":{finalCost},\"discount\":{discount},\"message\":\"{EscapeJson(message)}\"}}";

            return $"{{\"success\":false,\"message\":\"{EscapeJson(message)}\"}}";
        }

        // ── POST: Add Car ───────────────────────────────────────────────
        private string AddCar(string body)
        {
            string model = ExtractValue(body, "model");
            string category = ExtractValue(body, "category");
            string fuel = ExtractValue(body, "fuel");
            string rateStr = ExtractValue(body, "rate");

            if (!decimal.TryParse(rateStr, out decimal rate) || rate <= 0)
                return "{\"success\":false,\"message\":\"Invalid hourly rate\"}";
            if (string.IsNullOrWhiteSpace(model))
                return "{\"success\":false,\"message\":\"Model cannot be empty\"}";

            List<Car> cars = fileHandler.ReadCars();

            // Smart-fill ID (find lowest gap starting from C001)
            int idSeed = 1;
            while (true)
            {
                string checkID = "C" + idSeed.ToString("D3");
                bool found = false;
                foreach (Car c in cars) { if (c.GetCarID() == checkID) { found = true; break; } }
                if (!found) { var newCar = new Car(checkID, model, category, fuel, rate); cars.Add(newCar); fileHandler.SaveCars(cars); return $"{{\"success\":true,\"id\":\"{checkID}\"}}"; }
                idSeed++;
            }
        }

        // ── POST: Remove Car ────────────────────────────────────────────
        private string RemoveCar(string body)
        {
            string carId = ExtractValue(body, "carId");
            if (string.IsNullOrWhiteSpace(carId))
                return "{\"success\":false,\"message\":\"Car ID cannot be empty\"}";

            List<Car> cars = fileHandler.ReadCars();
            Car target = null;
            foreach (Car c in cars) { if (c.GetCarID() == carId) { target = c; break; } }

            if (target == null)
                return $"{{\"success\":false,\"message\":\"Car {carId} not found\"}}";
            if (target.GetStatus() == "Rented")
                return $"{{\"success\":false,\"message\":\"Cannot remove a rented car ({carId})\"}}";

            fileHandler.DeleteCarFile(carId);
            cars.Remove(target);
            fileHandler.SaveCars(cars);
            rentalManager.ReloadData();
            return $"{{\"success\":true,\"message\":\"Car {carId} removed successfully\"}}";
        }

        // ── POST: Add Maintenance ───────────────────────────────────────
        private string AddMaintenance(string body)
        {
            string carId = ExtractValue(body, "carId");
            string technicianName = ExtractValue(body, "technicianName");
            string description = ExtractValue(body, "description");

            if (string.IsNullOrWhiteSpace(carId)) return "{\"success\":false,\"message\":\"Car ID is required\"}";
            if (string.IsNullOrWhiteSpace(technicianName)) return "{\"success\":false,\"message\":\"Technician name cannot be empty\"}";
            if (string.IsNullOrWhiteSpace(description)) return "{\"success\":false,\"message\":\"Description cannot be empty\"}";

            string message;
            maintenanceManager.ReloadData();
            if (maintenanceManager.AddMaintenance(carId, technicianName, description, out message))
                return $"{{\"success\":true,\"message\":\"{EscapeJson(message)}\"}}";

            return $"{{\"success\":false,\"message\":\"{EscapeJson(message)}\"}}";
        }

        // ── POST: Complete Maintenance ──────────────────────────────────
        private string CompleteMaintenance(string body)
        {
            string maintenanceId = ExtractValue(body, "maintenanceId");
            if (string.IsNullOrWhiteSpace(maintenanceId))
                return "{\"success\":false,\"message\":\"Maintenance ID is required\"}";

            string message;
            maintenanceManager.ReloadData();
            if (maintenanceManager.CompleteMaintenance(maintenanceId, out message))
            {
                rentalManager.ReloadData();
                return $"{{\"success\":true,\"message\":\"{EscapeJson(message)}\"}}";
            }
            return $"{{\"success\":false,\"message\":\"{EscapeJson(message)}\"}}";
        }

        // ── POST: Save Revenue Report ───────────────────────────────────
        private string SaveRevenue(string body)
        {
            string generatedBy = ExtractValue(body, "generatedBy");
            List<Rental> rentals = fileHandler.ReadRentals();
            decimal total = 0;
            int count = 0;
            foreach (Rental r in rentals)
            {
                if (r.GetStatus() == "Completed")
                {
                    total += r.GetFinalCost();
                    count++;
                }
            }

            StringBuilder report = new StringBuilder();
            report.AppendLine("╔════════════════════════════════════════════════════════════════╗");
            report.AppendLine("║                      REVENUE REPORT                           ║");
            report.AppendLine("╚════════════════════════════════════════════════════════════════╝");
            report.AppendLine($"Generated:    {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            report.AppendLine($"Generated By: Agent ID {generatedBy}");
            report.AppendLine("─────────────────────────────────────────────────────────────────");
            report.AppendLine($"Total Completed Rentals: {count}");
            report.AppendLine($"TOTAL REVENUE:           ${total:F2}");
            report.AppendLine("═════════════════════════════════════════════════════════════════");

            fileHandler.SaveRevenueReport(report.ToString());
            return $"{{\"success\":true,\"total\":{total},\"count\":{count}}}";
        }

        // ── JSON value extractor ────────────────────────────────────────
        private string ExtractValue(string json, string key)
        {
            // Try quoted string value first
            string searchKey = "\"" + key + "\":\"";
            int startIndex = json.IndexOf(searchKey);
            if (startIndex != -1)
            {
                startIndex += searchKey.Length;
                int endIndex = json.IndexOf("\"", startIndex);
                return endIndex == -1 ? "" : json.Substring(startIndex, endIndex - startIndex);
            }

            // Try unquoted (numeric) value
            searchKey = "\"" + key + "\":";
            startIndex = json.IndexOf(searchKey);
            if (startIndex == -1) return "";
            startIndex += searchKey.Length;
            int end = json.IndexOf(",", startIndex);
            if (end == -1) end = json.IndexOf("}", startIndex);
            return end == -1 ? "" : json.Substring(startIndex, end - startIndex).Trim();
        }

        public void Stop()
        {
            isRunning = false;
            listener.Stop();
            listener.Close();
        }
    }
}