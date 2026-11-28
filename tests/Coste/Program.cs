// Mide cuánta CPU y memoria gasta el motor según qué fuentes estén activas.
// Uso: Coste.exe <segundos> <sensores:0|1> <contadoresGpu:0|1>
using System.Diagnostics;
using MonitorPC.Core;

int seg = int.Parse(args[0]);
using var m = new Motor { UsarSensores = args[1] == "1", UsarContadoresGpu = args[2] == "1" };
int n = 0;
m.Muestra += _ => n++;
m.Iniciar();
Thread.Sleep(4000); // arranque fuera de la medida
var yo = Process.GetCurrentProcess();
var c0 = yo.TotalProcessorTime;
var sw = Stopwatch.StartNew();
Thread.Sleep(seg * 1000);
yo.Refresh();
double cpu = (yo.TotalProcessorTime - c0).TotalSeconds / sw.Elapsed.TotalSeconds * 100;
Console.WriteLine($"sensores={args[1]} contadoresGpu={args[2]}: {cpu:0.00} % de un núcleo | RAM {yo.WorkingSet64 / 1048576} MB | privada {yo.PrivateMemorySize64 / 1048576} MB | muestras {n}");
