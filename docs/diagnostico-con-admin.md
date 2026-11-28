# Diagnóstico de métricas — HOME

- Fecha: 2026-11-28 10:50
- Windows: 10.0.26300.0
- Ejecutado como administrador: SÍ

## Fuentes nativas de Windows

| Área | Métrica | Fuente | Estado | Valor |
| :--- | :--- | :--- | :--- | :--- |
| CPU | Modelo | Registro | Disponible | Intel(R) Core(TM) i7-10700 CPU @ 2.90GHz |
| CPU | Hilos lógicos | .NET | Disponible | 16 |
| CPU | Uso total | Contador de Windows | Disponible | 67,2 % |
| CPU | Uso por hilo | Contador de Windows | Disponible | 16 hilos; máx 103 % |
| CPU | Frecuencia actual | Contador de Windows + Registro | Disponible | 4,05 GHz (base 2,90) |
| CPU | Procesos (lista) | .NET | Disponible | 439 procesos |
| RAM | Total / en uso | GlobalMemoryStatusEx | Disponible | 25,1 GB de 31,8 GB (78 %) |
| RAM | Caché / comprometida | GetPerformanceInfo | Disponible | caché 9,9 GB; comprometida 38,4 GB de 67,2 GB |
| RAM | Módulos y velocidad | WMI | Disponible | 16,0 GB a 2400 MHz; 16,0 GB a 2400 MHz |
| GPU | Adaptadores y VRAM | Registro | Disponible | Intel(R) UHD Graphics 630; NVIDIA GeForce RTX 5060 Ti (15,9 GB) |
| GPU | Uso por motor | Contador de Windows | Disponible | 0187EB: 3D 1 %, Copy 0 %, Security_1 0 % / 01BBB8: 3D 0 % / 01BC19: 3D 0 %, GDI Render 0 %, VideoProcessing 0 % |
| GPU | VRAM dedicada en uso | Contador de Windows | Disponible | 0187EB: 1,4 GB / 01BBB8: 0,0 GB / 01BC19: 0,0 GB |
| GPU | VRAM compartida en uso | Contador de Windows | Disponible | 0187EB: 0,1 GB / 01BBB8: 0,0 GB / 01BC19: 0,0 GB |
| Disco | Volúmenes y espacio | DriveInfo | Disponible | C:\ 400,8 GB de 464,6 GB; D:\ 213,2 GB de 238,5 GB; E:\ 0,1 GB de 292,5 GB; F:\ 1187,6 GB de 1570,5 GB; G:\ 3307,5 GB de 4657,5 GB; J:\ 215,3 GB de 3726,0 GB |
| Disco | Disco físico del sistema | IOCTL de volumen | Disponible | C: está en el disco 2 |
| Disco | Disco 0: HS-SSD-WAVE(S) 256G [SATA] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 1: ST2000DM008-2FR102 [SATA] — temperatura | IOCTL de almacenamiento | Disponible | 42 °C |
| Disco | Disco 2 (sistema): KINGSTON SNV2S500G [NVMe] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 3: WD My Passport 2627 [USB] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 4: ADATA HD710 PRO [USB] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Lectura / escritura | Contador de Windows | Disponible | [0 D:] L 0,0 E 0,0 MB/s; [1 E: F:] L 48,1 E 0,5 MB/s; [2 C:] L 12,6 E 9,5 MB/s; [3 G:] L 0,0 E 0,0 MB/s; [4 J:] L 0,0 E 0,0 MB/s |
| Red | Adaptador activo e IP | .NET | Disponible | Realtek Gaming GbE Family Controller (1000 Mb/s) |
| Red | Descarga / subida | Contador de Windows | Disponible | 1 adaptadores; total ↓ 0 ↑ 0 KB/s |
| Red | Bytes acumulados | .NET | Disponible | ↓ 807,4 GB ↑ 71,1 GB |
| Energía | Batería | GetSystemPowerStatus | Disponible | Sin batería (equipo de escritorio) |

## Sensores de hardware (LibreHardwareMonitor)

| Tipo | Componente | Sensor | Nombre | Valor |
| :--- | :--- | :--- | :--- | :--- |
| Cpu | Intel Core i7-10700 | Load | CPU Core #1 Thread #1 | 67,77 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #1 Thread #2 | 76,78 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #2 Thread #1 | 70,77 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #2 Thread #2 | 78,52 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #3 Thread #1 | 53,71 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #3 Thread #2 | 58,29 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #4 Thread #1 | 56,08 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #4 Thread #2 | 58,14 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #5 Thread #1 | 54,66 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #5 Thread #2 | 54,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #6 Thread #1 | 55,45 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #6 Thread #2 | 55,61 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #7 Thread #1 | 51,66 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #7 Thread #2 | 54,19 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #8 Thread #1 | 51,5 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #8 Thread #2 | 55,92 |
| Cpu | Intel Core i7-10700 | Load | CPU Total | 59,6 |
| Cpu | Intel Core i7-10700 | Load | CPU Core Max | 78,52 |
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
| Memory | Virtual Memory | Data | Memory Used | 39,44 |
| Memory | Virtual Memory | Data | Memory Available | 27,81 |
| Memory | Virtual Memory | Load | Memory | 58,65 |
| Memory | Total Memory | Data | Memory Used | 25,95 |
| Memory | Total Memory | Data | Memory Available | 5,88 |
| Memory | Total Memory | Load | Memory | 81,52 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Temperature | GPU Core | 48 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Clock | GPU Core | 622 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Clock | GPU Memory | 405 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Fan | GPU Fan 1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Fan | GPU Fan 2 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Control | GPU Fan 1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Control | GPU Fan 2 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Core | 1 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Memory Controller | 9 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Video Engine | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Bus | 36 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Power | 8,23 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Board Power | 9,73 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Voltage | GPU Core Voltage | 0,71 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | D3D Dedicated Memory Used | 1426,82 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | D3D Shared Memory Used | 99,31 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D 3D | 5,79 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Video Decode | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0,06 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Security | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Video Encode | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Optical Flow Accelerator 0 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D JPEG Decode 0 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D VR | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0,87 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Security_1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Temperature | GPU Memory Junction | 62 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Total | 16311 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Free | 14641 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Used | 1669 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Memory | 10,24 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Power | GPU Package | 13,65 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Throughput | GPU PCIe Rx | 1684480 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Throughput | GPU PCIe Tx | 1777664 |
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
| Storage | KINGSTON SNV2S500G | Temperature | Composite Temperature | 59 |
| Storage | KINGSTON SNV2S500G | Temperature | Temperature #2 | 68,85 |
| Storage | KINGSTON SNV2S500G | Temperature | Warning Temperature | 76 |
| Storage | KINGSTON SNV2S500G | Temperature | Critical Temperature | 78 |
| Storage | KINGSTON SNV2S500G | Level | Life | 90 |
| Storage | KINGSTON SNV2S500G | Data | Data Read | 64697 |
| Storage | KINGSTON SNV2S500G | Data | Data Written | 64364 |
| Storage | KINGSTON SNV2S500G | Factor | Power On Count | 2318 |
| Storage | KINGSTON SNV2S500G | Factor | Power On Hours | 3525 |
| Storage | KINGSTON SNV2S500G | Load | Used Space | 85,99 |
| Storage | KINGSTON SNV2S500G | Data | Free Space | 70,08 |
| Storage | KINGSTON SNV2S500G | Data | Total Space | 500,11 |
| Storage | KINGSTON SNV2S500G | Load | Read Activity | 0 |
| Storage | KINGSTON SNV2S500G | Load | Write Activity | 0 |
| Storage | KINGSTON SNV2S500G | Load | Total Activity | 100 |
| Storage | KINGSTON SNV2S500G | Throughput | Read Rate | (sin lectura) |
| Storage | KINGSTON SNV2S500G | Throughput | Write Rate | (sin lectura) |
| Storage | KINGSTON SNV2S500G | Level | Available Spare | 100 |
| Storage | KINGSTON SNV2S500G | Level | Available Spare Threshold | 10 |
| Storage | KINGSTON SNV2S500G | Level | Percentage Used | 10 |
| Storage | HS-SSD-WAVE(S) 256G  | Temperature | Temperature | 31 |
| Storage | HS-SSD-WAVE(S) 256G  | Level | Life | 96 |
| Storage | HS-SSD-WAVE(S) 256G  | Data | Data Read | 3448 |
| Storage | HS-SSD-WAVE(S) 256G  | Data | Data Written | 1849 |
| Storage | HS-SSD-WAVE(S) 256G  | Factor | Power On Count | 758 |
| Storage | HS-SSD-WAVE(S) 256G  | Factor | Power On Hours | 2778 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Used Space | 89,42 |
| Storage | HS-SSD-WAVE(S) 256G  | Data | Free Space | 27,09 |
| Storage | HS-SSD-WAVE(S) 256G  | Data | Total Space | 256,06 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Read Activity | 0 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Write Activity | 0 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Total Activity | 100 |
| Storage | HS-SSD-WAVE(S) 256G  | Throughput | Read Rate | (sin lectura) |
| Storage | HS-SSD-WAVE(S) 256G  | Throughput | Write Rate | (sin lectura) |
| Storage | TOSHIBA MQ04ABB400 | Temperature | Temperature | 33 |
| Storage | TOSHIBA MQ04ABB400 | Factor | Power On Count | 1562 |
| Storage | TOSHIBA MQ04ABB400 | Factor | Power On Hours | 12542 |
| Storage | TOSHIBA MQ04ABB400 | Load | Used Space | 5,78 |
| Storage | TOSHIBA MQ04ABB400 | Data | Free Space | 3769,65 |
| Storage | TOSHIBA MQ04ABB400 | Data | Total Space | 4000,79 |
| Storage | TOSHIBA MQ04ABB400 | Load | Read Activity | 0 |
| Storage | TOSHIBA MQ04ABB400 | Load | Write Activity | 0 |
| Storage | TOSHIBA MQ04ABB400 | Load | Total Activity | 100 |
| Storage | TOSHIBA MQ04ABB400 | Throughput | Read Rate | (sin lectura) |
| Storage | TOSHIBA MQ04ABB400 | Throughput | Write Rate | (sin lectura) |
| Storage | WDC WD50NDZW-11A8JS1 | Temperature | Temperature | 46 |
| Storage | WDC WD50NDZW-11A8JS1 | Factor | Power On Count | 1564 |
| Storage | WDC WD50NDZW-11A8JS1 | Factor | Power On Hours | 31908 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Used Space | 71,02 |
| Storage | WDC WD50NDZW-11A8JS1 | Data | Free Space | 1449,51 |
| Storage | WDC WD50NDZW-11A8JS1 | Data | Total Space | 5000,95 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Read Activity | 0 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Write Activity | 0 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Total Activity | 100 |
| Storage | WDC WD50NDZW-11A8JS1 | Throughput | Read Rate | (sin lectura) |
| Storage | WDC WD50NDZW-11A8JS1 | Throughput | Write Rate | (sin lectura) |
| Storage | ST2000DM008-2FR102 | Temperature | Temperature | 43 |
| Storage | ST2000DM008-2FR102 | Factor | Power On Count | 4520 |
| Storage | ST2000DM008-2FR102 | Factor | Power On Hours | 17158 |
| Storage | ST2000DM008-2FR102 | Load | Used Space | -922153000 |
| Storage | ST2000DM008-2FR102 | Data | Free Space | 18446740000 |
| Storage | ST2000DM008-2FR102 | Data | Total Space | 2000,4 |
| Storage | ST2000DM008-2FR102 | Load | Read Activity | 0 |
| Storage | ST2000DM008-2FR102 | Load | Write Activity | 0 |
| Storage | ST2000DM008-2FR102 | Load | Total Activity | 100 |
| Storage | ST2000DM008-2FR102 | Throughput | Read Rate | (sin lectura) |
| Storage | ST2000DM008-2FR102 | Throughput | Write Rate | (sin lectura) |
