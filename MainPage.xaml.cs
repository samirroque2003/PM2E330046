using Microsoft.Maui.Controls.Maps;
using Microsoft.Maui.Maps;

namespace MiPrimerMapa
{
    public partial class MainPage : ContentPage
    {
        // Centro actual del mapa (inicia en el primer punto)
        private Location estoyAqui = new Location(14.0723, -87.1921);
        private readonly Location puntoSucursalJuticalpa = new Location(14.6667, -86.2167);
        private readonly Location puntoSucursalTegucigalpa = new Location(14.0723, -87.1921);
        private readonly Location puntoSucursalCatacamas = new Location(14.8333, -85.8833);

        private const double LimiteEntregaGratisKm = 25.0;
        private const double LimiteCoberturaPagoKm = 100.0;

        public MainPage()
        {
            InitializeComponent();

            AgregarPinesIniciales();
            MirarPunto(80);
        }

        private void AgregarPinesIniciales()
        {
            Mapa.Pins.Clear();

            var pinPrincipal = new Pin
            {
                Label = "Estoy aquí",
                Address = "Ubicación inicial",
                Location = estoyAqui,
                Type = PinType.Place
            };

            var pinSucursalJuticalpa = new Pin
            {
                Label = "Sucursal 2",
                Address = "Juticalpa",
                Location = puntoSucursalJuticalpa,
                Type = PinType.Place
            };
            var pinSucursalTegucigalpa = new Pin
            {
                Label = "Sucursal 1",
                Address = "Tegucigalpa",
                Location = puntoSucursalTegucigalpa,
                Type = PinType.Place
            };

            var pinSucursalCatacamas = new Pin
            {
                Label = "Sucursal 3",
                Address = "Catacamas",
                Location = puntoSucursalCatacamas,
                Type = PinType.Place
            };

            Mapa.Pins.Add(pinPrincipal);
            Mapa.Pins.Add(pinSucursalJuticalpa);
            Mapa.Pins.Add(pinSucursalTegucigalpa);
            Mapa.Pins.Add(pinSucursalCatacamas);
        }

        // Método reutilizable para acercar o alejar respecto al punto actual
        private void MirarPunto(double kilometros)
        {
            Mapa.MoveToRegion(
                MapSpan.FromCenterAndRadius(
                    estoyAqui,
                    Distance.FromKilometers(kilometros)));
        }

        private (string TipoEntrega, double DistanciaKm, string OrigenNombre, Location OrigenUbicacion) EvaluarEntrega(Location destinoEntrega)
        {
            var sucursales = new[]
            {
                (Nombre: "Sucursal 1 (Tegucigalpa)", Ubicacion: puntoSucursalTegucigalpa),
                (Nombre: "Sucursal 2 (Juticalpa)", Ubicacion: puntoSucursalJuticalpa),
                (Nombre: "Sucursal 3 (Catacamas)", Ubicacion: puntoSucursalCatacamas)
            };

            var sucursalMasCercana = sucursales
                .OrderBy(s => Location.CalculateDistance(s.Ubicacion, destinoEntrega, DistanceUnits.Kilometers))
                .First();

            double distanciaKm = Location.CalculateDistance(
                sucursalMasCercana.Ubicacion,
                destinoEntrega,
                DistanceUnits.Kilometers);

            string tipoEntrega;
            if (distanciaKm <= LimiteEntregaGratisKm)
            {
                tipoEntrega = "Entrega gratis";
            }
            else if (distanciaKm <= LimiteCoberturaPagoKm)
            {
                tipoEntrega = "Entrega con pago";
            }
            else
            {
                tipoEntrega = "Fuera de cobertura";
            }

            return (tipoEntrega, distanciaKm, sucursalMasCercana.Nombre, sucursalMasCercana.Ubicacion);
        }

        private void OnSucursalMasCercanaClicked(object sender, EventArgs e)
        {
            var entrega = EvaluarEntrega(estoyAqui);

            lblEstado.Text = $"{entrega.OrigenNombre} ({entrega.DistanciaKm:F1} km): {entrega.TipoEntrega}";

            Mapa.MoveToRegion(
                MapSpan.FromCenterAndRadius(
                    entrega.OrigenUbicacion,
                    Distance.FromKilometers(10)));
        }

        private void OnAcercarClicked(object sender, EventArgs e) => MirarPunto(1);

        private void OnAlejarClicked(object sender, EventArgs e) => MirarPunto(5);

        private async void OnObtenerCoordenadasClicked(object? sender, EventArgs e)
        {
            try
            {
                // Paso 1: Solicitar permiso de ubicación en uso
                var permiso = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

                if (permiso != PermissionStatus.Granted)
                {
                    lblEstado.Text = "Sin permiso de ubicación.";
                    return;
                }

                // Paso 2: Configurar solicitud GPS con precisión media y timeout de 10s
                var peticion = new GeolocationRequest(
                    GeolocationAccuracy.Medium,
                    TimeSpan.FromSeconds(10));

                // Paso 3: Obtener ubicación actual
                Location? ubicacion = await Geolocation.Default.GetLocationAsync(peticion);

                if (ubicacion == null)
                {
                    lblEstado.Text = "No se pudo leer el GPS. Intenta de nuevo.";
                    return;
                }

                // Paso 4: Mostrar coordenadas, mantener sucursales y centrar el mapa
                estoyAqui = new Location(ubicacion.Latitude, ubicacion.Longitude);
                AgregarPinesIniciales();

                var entrega = EvaluarEntrega(estoyAqui);
                lblEstado.Text = $"Latitud: {ubicacion.Latitude:F5}\nLongitud: {ubicacion.Longitude:F5}\n" +
                                 $"{entrega.OrigenNombre} ({entrega.DistanciaKm:F1} km): {entrega.TipoEntrega}";

                Mapa.MoveToRegion(
                    MapSpan.FromCenterAndRadius(
                        estoyAqui,
                        Distance.FromKilometers(1)));
            }
            catch (FeatureNotEnabledException)
            {
                lblEstado.Text = "Activa el GPS del teléfono.";
            }
            catch (FeatureNotSupportedException)
            {
                lblEstado.Text = "El equipo no tiene GPS.";
            }
            catch (PermissionException)
            {
                lblEstado.Text = "Permiso denegado por el usuario.";
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine(ex.ToString());
                lblEstado.Text = $"Error: {ex.Message}";
            }
        }
    }
}
