# Diagnóstico de métricas — HOME

- Fecha: 2026-11-28 10:38
- Windows: 10.0.26300.0
- Ejecutado como administrador: NO

## Fuentes nativas de Windows

| Área | Métrica | Fuente | Estado | Valor |
| :--- | :--- | :--- | :--- | :--- |
| CPU | Modelo | Registro | Disponible | Intel(R) Core(TM) i7-10700 CPU @ 2.90GHz |
| CPU | Hilos lógicos | .NET | Disponible | 16 |
| CPU | Uso total | Contador de Windows | Disponible | 113,8 % |
| CPU | Uso por hilo | Contador de Windows | Disponible | 16 hilos; máx 121 % |
| CPU | Frecuencia actual | Contador de Windows + Registro | Disponible | 3,74 GHz (base 2,90) |
| CPU | Procesos (lista) | .NET | Disponible | 449 procesos |
| RAM | Total / en uso | GlobalMemoryStatusEx | Disponible | 23,1 GB de 31,8 GB (72 %) |
| RAM | Caché / comprometida | GetPerformanceInfo | Disponible | caché 11,3 GB; comprometida 36,2 GB de 67,2 GB |
| RAM | Módulos y velocidad | WMI | Disponible | 16,0 GB a 2400 MHz; 16,0 GB a 2400 MHz |
| GPU | Adaptadores y VRAM | Registro | Disponible | Intel(R) UHD Graphics 630; NVIDIA GeForce RTX 5060 Ti (15,9 GB) |
| GPU | Uso por motor | Contador de Windows | Disponible | 0187EB: 3D 10 %, Copy 1 %, Security_1 0 % / 01BBB8: 3D 0 % / 01BC19: 3D 0 %, GDI Render 0 %, VideoProcessing 0 % |
| GPU | VRAM dedicada en uso | Contador de Windows | Disponible | 0187EB: 1,6 GB / 01BBB8: 0,0 GB / 01BC19: 0,0 GB |
| GPU | VRAM compartida en uso | Contador de Windows | Disponible | 0187EB: 0,1 GB / 01BBB8: 0,0 GB / 01BC19: 0,0 GB |
| Disco | Volúmenes y espacio | DriveInfo | Disponible | C:\ 400,1 GB de 464,6 GB; D:\ 211,1 GB de 238,5 GB; E:\ 0,1 GB de 292,5 GB; F:\ 1187,6 GB de 1570,5 GB; G:\ 3307,5 GB de 4657,5 GB; J:\ 215,3 GB de 3726,0 GB |
| Disco | Disco físico del sistema | IOCTL de volumen | Disponible | C: está en el disco 2 |
| Disco | Disco 0: HS-SSD-WAVE(S) 256G [SATA] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 1: ST2000DM008-2FR102 [SATA] — temperatura | IOCTL de almacenamiento | Disponible | 42 °C |
| Disco | Disco 2 (sistema): KINGSTON SNV2S500G [NVMe] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 3: WD My Passport 2627 [USB] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 4: ADATA HD710 PRO [USB] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Lectura / escritura | Contador de Windows | Disponible | [0 D:] L 0,0 E 0,0 MB/s; [1 E: F:] L 0,0 E 0,0 MB/s; [2 C:] L 7,7 E 1,1 MB/s; [3 G:] L 0,0 E 0,0 MB/s; [4 J:] L 0,0 E 0,0 MB/s |
| Red | Adaptador activo e IP | .NET | Disponible | Realtek Gaming GbE Family Controller (1000 Mb/s) |
| Red | Descarga / subida | Contador de Windows | Disponible | 1 adaptadores; total ↓ 3 ↑ 9 KB/s |
| Red | Bytes acumulados | .NET | Disponible | ↓ 807,4 GB ↑ 71,0 GB |
| Energía | Batería | GetSystemPowerStatus | Disponible | Sin batería (equipo de escritorio) |

## Sensores de hardware (LibreHardwareMonitor)

| Tipo | Componente | Sensor | Nombre | Valor |
| :--- | :--- | :--- | :--- | :--- |
| Cpu | Intel Core i7-10700 | Load | CPU Core #1 Thread #1 | 87,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #1 Thread #2 | 92,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #2 Thread #1 | 92,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #2 Thread #2 | 100 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #3 Thread #1 | 95 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #3 Thread #2 | 95 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #4 Thread #1 | 87,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #4 Thread #2 | 97,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #5 Thread #1 | 85 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #5 Thread #2 | 85 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #6 Thread #1 | 97,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #6 Thread #2 | 92,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #7 Thread #1 | 80 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #7 Thread #2 | 87,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #8 Thread #1 | 95 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #8 Thread #2 | 100 |
| Cpu | Intel Core i7-10700 | Load | CPU Total | 91,88 |
| Cpu | Intel Core i7-10700 | Load | CPU Core Max | 100 |
| Cpu | Intel Core i7-10700 | Temperature | Core Max | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | Core Average | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #1 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #2 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #3 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #4 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #5 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #6 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #7 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #8 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Package | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #1 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #2 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #3 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #4 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #5 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #6 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #7 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #8 Distance to TjMax | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #1 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #2 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #3 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #4 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #5 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #6 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #7 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #8 | (sin lectura) |
| Cpu | Intel Core i7-10700 | Power | CPU Package | 0 |
| Cpu | Intel Core i7-10700 | Power | CPU Cores | 0 |
| Cpu | Intel Core i7-10700 | Power | CPU Memory | 0 |
| Cpu | Intel Core i7-10700 | Power | CPU Platform | 0 |
| Memory | Virtual Memory | Data | Memory Used | 36,3 |
| Memory | Virtual Memory | Data | Memory Available | 30,94 |
| Memory | Virtual Memory | Load | Memory | 53,98 |
| Memory | Total Memory | Data | Memory Used | 23,15 |
| Memory | Total Memory | Data | Memory Available | 8,68 |
| Memory | Total Memory | Load | Memory | 72,72 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Temperature | GPU Core | 48,82 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Clock | GPU Core | 1185 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Clock | GPU Memory | 7001 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Fan | GPU Fan 1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Fan | GPU Fan 2 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Control | GPU Fan 1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Control | GPU Fan 2 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Core | 6 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Memory Controller | 2 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Video Engine | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Bus | 91 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Power | 11,25 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Board Power | 13,26 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Voltage | GPU Core Voltage | 0,77 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | D3D Dedicated Memory Used | 1596,32 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | D3D Shared Memory Used | 90,88 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D 3D | 6,33 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Video Decode | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0,05 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Security | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Video Encode | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Optical Flow Accelerator 0 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D JPEG Decode 0 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D VR | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0,23 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Security_1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Temperature | GPU Memory Junction | 62 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Total | 16311 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Free | 14471 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Used | 1839 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Memory | 11,28 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Power | GPU Package | 20,56 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Throughput | GPU PCIe Rx | 252553200 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Throughput | GPU PCIe Tx | 46984190 |
| GpuIntel | Intel(R) UHD Graphics 630 | Power | GPU Power | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | SmallData | D3D Shared Memory Total | 16297,32 |
| GpuIntel | Intel(R) UHD Graphics 630 | SmallData | D3D Shared Memory Free | (sin lectura) |
| GpuIntel | Intel(R) UHD Graphics 630 | SmallData | D3D Shared Memory Used | 11,85 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D 3D | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D Video Decode | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D Copy | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D Video Processing | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D Video Decode | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D  | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D  | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D  | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D  | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D Overlay | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D GDI Render | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D Video Processing | 0 |
| GpuIntel | Intel(R) UHD Graphics 630 | Load | D3D  | 0 |
