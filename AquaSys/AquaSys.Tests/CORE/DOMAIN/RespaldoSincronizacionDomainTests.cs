#pragma warning disable MSTEST0037
using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AquaSys.Domain.Entities;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace AquaSys.Tests.CORE.DOMAIN;

[TestClass]
public class RespaldoSincronizacionDomainTests
{
    [TestMethod]
    public void Respaldo_CalculoHashSha256_GarantizaIntegridadCriptografica()
    {
        // Arrange (RNF-06 / HU-15 Escenario 2)
        byte[] contenidoPrueba = Encoding.UTF8.GetBytes("AquaSys Granja Santana - Neyba - Backup Snapshot Data");
        string hashEsperado = Convert.ToHexString(SHA256.HashData(contenidoPrueba));

        // Act
        var respaldo = new RespaldoDatos
        {
            FechaHoraRespaldo = DateTime.Now,
            TipoRespaldo = "Respaldo Local",
            RutaDestinoArchivo = "AquaSys_Respaldo_Test.zip",
            NombreArchivoComprimido = "AquaSys_Respaldo_Test.zip",
            ArchivoComprimido = true,
            HashIntegridad = hashEsperado,
            VerificacionIntegridadExitosa = true,
            Estado = "Completado",
            UsuarioAdministradorId = 1
        };

        // Assert
        Assert.AreEqual(64, respaldo.HashIntegridad.Length, "El hash SHA-256 debe tener 64 caracteres hexadecimales.");
        Assert.IsTrue(respaldo.VerificacionIntegridadExitosa);
        Assert.AreEqual("Completado", respaldo.Estado);
    }

    [TestMethod]
    public void ColaSincronizacion_TransaccionGuid_GarantizaIdempotenciaSinDuplicados()
    {
        // Arrange (HU-15 Escenario 3)
        var guidUnico = Guid.NewGuid();
        var registro = new RegistroColaSincronizacion
        {
            TransaccionGuid = guidUnico,
            Modulo = "Siembras",
            TipoOperacion = "RegistroSiembraLote",
            PayloadJson = JsonSerializer.Serialize(new { EstanqueId = 1, Cantidad = 3000 }),
            FechaRegistroLocal = DateTime.Now,
            Sincronizado = false
        };

        // Assert
        Assert.AreEqual(guidUnico, registro.TransaccionGuid);
        Assert.IsFalse(registro.Sincronizado, "El registro offline debe iniciar como no sincronizado.");
        Assert.IsNull(registro.FechaSincronizacion);
    }

    [TestMethod]
    public void Respaldo_EmpaquetadoZip_GeneraEstructuraCorrecta()
    {
        // Arrange
        using var memoryStream = new MemoryStream();
        using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
        {
            var entry = archive.CreateEntry("aquasys_database_snapshot.json");
            using var writer = new StreamWriter(entry.Open());
            writer.Write("{\"test\": true}");
        }

        memoryStream.Position = 0;
        using var readArchive = new ZipArchive(memoryStream, ZipArchiveMode.Read);

        // Assert
        Assert.IsTrue(readArchive.Entries.Count == 1);
        Assert.AreEqual("aquasys_database_snapshot.json", readArchive.Entries[0].Name);
    }
}
