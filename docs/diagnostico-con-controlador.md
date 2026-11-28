# Diagnóstico de métricas — HOME

- Fecha: 2026-11-28 13:53
- Windows: 10.0.26300.0
- Ejecutado como administrador: SÍ

## Fuentes nativas de Windows

| Área | Métrica | Fuente | Estado | Valor |
| :--- | :--- | :--- | :--- | :--- |
| CPU | Modelo | Registro | Disponible | Intel(R) Core(TM) i7-10700 CPU @ 2.90GHz |
| CPU | Hilos lógicos | .NET | Disponible | 16 |
| CPU | Uso total | Contador de Windows | Disponible | 26,1 % |
| CPU | Uso por hilo | Contador de Windows | Disponible | 16 hilos; máx 67 % |
| CPU | Frecuencia actual | Contador de Windows + Registro | Disponible | 4,59 GHz (base 2,90) |
| CPU | Procesos (lista) | .NET | Disponible | 449 procesos |
| RAM | Total / en uso | GlobalMemoryStatusEx | Disponible | 15,7 GB de 31,8 GB (49 %) |
| RAM | Caché / comprometida | GetPerformanceInfo | Disponible | caché 8,2 GB; comprometida 31,5 GB de 67,2 GB |
| RAM | Módulos y velocidad | WMI | Disponible | 16,0 GB a 2400 MHz; 16,0 GB a 2400 MHz |
| GPU | Adaptadores y VRAM | Registro | Disponible | Intel(R) UHD Graphics 630; NVIDIA GeForce RTX 5060 Ti (15,9 GB) |
| GPU | Uso por motor | Contador de Windows | Disponible | 0187EB: 3D 1 %, Copy 0 %, Security_1 0 % / 01BBB8: 3D 0 % / 01BC19: 3D 0 %, GDI Render 0 %, VideoProcessing 0 % |
| GPU | VRAM dedicada en uso | Contador de Windows | Disponible | 0187EB: 1,3 GB / 01BBB8: 0,0 GB / 01BC19: 0,0 GB |
| GPU | VRAM compartida en uso | Contador de Windows | Disponible | 0187EB: 0,1 GB / 01BBB8: 0,0 GB / 01BC19: 0,0 GB |
| Disco | Volúmenes y espacio | DriveInfo | Disponible | C:\ 391,2 GB de 464,6 GB; D:\ 213,2 GB de 238,5 GB; E:\ 0,1 GB de 292,5 GB; F:\ 1191,1 GB de 1570,5 GB; G:\ 3307,5 GB de 4657,5 GB; J:\ 215,3 GB de 3726,0 GB |
| Disco | Disco físico del sistema | IOCTL de volumen | Disponible | C: está en el disco 2 |
| Disco | Disco 0: HS-SSD-WAVE(S) 256G [SATA] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 1: ST2000DM008-2FR102 [SATA] — temperatura | IOCTL de almacenamiento | Disponible | 45 °C |
| Disco | Disco 2 (sistema): KINGSTON SNV2S500G [NVMe] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 3: WD My Passport 2627 [USB] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Disco 4: ADATA HD710 PRO [USB] — temperatura | IOCTL de almacenamiento | No disponible |  |
| Disco | Lectura / escritura | Contador de Windows | Disponible | [0 D:] L 0,0 E 0,0 MB/s; [1 E: F:] L 0,0 E 0,0 MB/s; [2 C:] L 0,0 E 5,2 MB/s; [3 G:] L 0,0 E 0,0 MB/s; [4 J:] L 0,0 E 0,0 MB/s |
| Red | Adaptador activo e IP | .NET | Disponible | Realtek Gaming GbE Family Controller (1000 Mb/s) |
| Red | Descarga / subida | Contador de Windows | Disponible | 1 adaptadores; total ↓ 1 ↑ 1 KB/s |
| Red | Bytes acumulados | .NET | Disponible | ↓ 847,9 GB ↑ 74,2 GB |
| Energía | Batería | GetSystemPowerStatus | Disponible | Sin batería (equipo de escritorio) |

## Sensores de hardware (LibreHardwareMonitor)

| Tipo | Componente | Sensor | Nombre | Valor |
| :--- | :--- | :--- | :--- | :--- |
| SuperIO | ITE IT8689E | Control | Fan #1 | (sin lectura) |
| SuperIO | ITE IT8689E | Control | Fan #2 | (sin lectura) |
| SuperIO | ITE IT8689E | Control | Fan #3 | 50 |
| SuperIO | ITE IT8689E | Control | Fan #4 | (sin lectura) |
| SuperIO | ITE IT8689E | Control | Fan #5 | (sin lectura) |
| SuperIO | ITE IT8689E | Control | Fan #6 | (sin lectura) |
| SuperIO | ITE IT8689E | Voltage | Voltage #1 | 1,22 |
| SuperIO | ITE IT8689E | Voltage | Voltage #2 | 2 |
| SuperIO | ITE IT8689E | Voltage | Voltage #3 | 2,04 |
| SuperIO | ITE IT8689E | Voltage | Voltage #4 | 1,99 |
| SuperIO | ITE IT8689E | Voltage | Voltage #5 | 0,01 |
| SuperIO | ITE IT8689E | Voltage | Voltage #6 | 1,02 |
| SuperIO | ITE IT8689E | Voltage | Voltage #7 | 1,2 |
| SuperIO | ITE IT8689E | Voltage | +3V Standby | 3,38 |
| SuperIO | ITE IT8689E | Voltage | CMOS Battery | 3,17 |
| SuperIO | ITE IT8689E | Temperature | Temperature #1 | 47 |
| SuperIO | ITE IT8689E | Temperature | Temperature #2 | 55 |
| SuperIO | ITE IT8689E | Temperature | Temperature #3 | 88 |
| SuperIO | ITE IT8689E | Temperature | Temperature #5 | 78 |
| SuperIO | ITE IT8689E | Temperature | Temperature #6 | 59 |
| SuperIO | ITE IT8689E | Fan | Fan #1 | 3169,01 |
| SuperIO | ITE IT8689E | Fan | Fan #2 | 0 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #1 Thread #1 | 15,9 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #1 Thread #2 | 14,34 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #2 Thread #1 | 21,45 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #2 Thread #2 | 14,82 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #3 Thread #1 | 10,36 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #3 Thread #2 | 10,6 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #4 Thread #1 | 11,69 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #4 Thread #2 | 19,88 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #5 Thread #1 | 9,88 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #5 Thread #2 | 9,76 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #6 Thread #1 | 14,94 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #6 Thread #2 | 13,01 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #7 Thread #1 | 10,6 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #7 Thread #2 | 7,59 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #8 Thread #1 | 9,88 |
| Cpu | Intel Core i7-10700 | Load | CPU Core #8 Thread #2 | 9,4 |
| Cpu | Intel Core i7-10700 | Load | CPU Total | 12,76 |
| Cpu | Intel Core i7-10700 | Load | CPU Core Max | 21,45 |
| Cpu | Intel Core i7-10700 | Temperature | Core Max | 85 |
| Cpu | Intel Core i7-10700 | Temperature | Core Average | 81,25 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #1 | 85 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #2 | 80 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #3 | 78 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #4 | 82 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #5 | 80 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #6 | 83 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #7 | 81 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #8 | 81 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Package | 85 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #1 Distance to TjMax | 15 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #2 Distance to TjMax | 20 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #3 Distance to TjMax | 22 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #4 Distance to TjMax | 18 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #5 Distance to TjMax | 20 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #6 Distance to TjMax | 17 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #7 Distance to TjMax | 19 |
| Cpu | Intel Core i7-10700 | Temperature | CPU Core #8 Distance to TjMax | 19 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #1 | 4606,77 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #2 | 4606,77 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #3 | 4606,77 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #4 | 4606,77 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #5 | 4606,77 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #6 | 4606,77 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #7 | 4606,77 |
| Cpu | Intel Core i7-10700 | Clock | CPU Core #8 | 4606,77 |
| Cpu | Intel Core i7-10700 | Power | CPU Package | 31,91 |
| Cpu | Intel Core i7-10700 | Power | CPU Cores | 28,33 |
| Cpu | Intel Core i7-10700 | Power | CPU Memory | 0 |
| Cpu | Intel Core i7-10700 | Power | CPU Platform | 0 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core | 1,28 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #1 | 1,25 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #2 | 1,27 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #3 | 1,24 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #4 | 1,25 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #5 | 1,24 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #6 | 1,25 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #7 | 1,22 |
| Cpu | Intel Core i7-10700 | Voltage | CPU Core #8 | 1,25 |
| Cpu | Intel Core i7-10700 | Clock | Bus Speed | 100,15 |
| Memory | Virtual Memory | Data | Memory Used | 31,56 |
| Memory | Virtual Memory | Data | Memory Available | 35,69 |
| Memory | Virtual Memory | Load | Memory | 46,92 |
| Memory | Total Memory | Data | Memory Used | 15,69 |
| Memory | Total Memory | Data | Memory Available | 16,14 |
| Memory | Total Memory | Load | Memory | 49,29 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tCKAVGmin (Minimum Cycle Time) | 0,83 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tCKAVGmax (Maximum Cycle Time) | 1,6 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tAA (CAS Latency Time) | 13,75 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRCD (RAS to CAS Delay Time) | 13,75 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRP (Row Precharge Delay Time) | 13,75 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRAS (Active to Precharge Delay Time) | 32 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRC (Active to Active/Refresh Delay Time) | 45,75 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRFC1 (Refresh Recovery Delay Time) | 350 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRFC2 (Refresh Recovery Delay Time) | 260 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRFC4 (Refresh Recovery Delay Time) | 160 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tFAW (Four Activate Window Time) | 21 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRRD_S (Activate to Activate Delay Time) | 3,3 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tRRD_L (Activate to Activate Delay Time) | 4,9 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tCCD_L (CAS to CAS Delay Time) | 5 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tWR (Write Recovery Time) | 15 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tWTR_S (Write to Read Time) | 2,5 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Timing | tWTR_L (Write to Read Time) | 7,5 |
| Memory | Kingston - KF3200C16D4/16GX (#0) | Data | Capacity | 16 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tCKAVGmin (Minimum Cycle Time) | 0,83 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tCKAVGmax (Maximum Cycle Time) | 1,6 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tAA (CAS Latency Time) | 13,75 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRCD (RAS to CAS Delay Time) | 13,75 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRP (Row Precharge Delay Time) | 13,75 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRAS (Active to Precharge Delay Time) | 32 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRC (Active to Active/Refresh Delay Time) | 45,75 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRFC1 (Refresh Recovery Delay Time) | 350 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRFC2 (Refresh Recovery Delay Time) | 260 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRFC4 (Refresh Recovery Delay Time) | 160 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tFAW (Four Activate Window Time) | 21 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRRD_S (Activate to Activate Delay Time) | 3,3 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tRRD_L (Activate to Activate Delay Time) | 4,9 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tCCD_L (CAS to CAS Delay Time) | 5 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tWR (Write Recovery Time) | 15 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tWTR_S (Write to Read Time) | 2,5 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Timing | tWTR_L (Write to Read Time) | 7,5 |
| Memory | Kingston - KF3200C16D4/16GX (#2) | Data | Capacity | 16 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Temperature | GPU Core | 45,5 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Clock | GPU Core | 427 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Clock | GPU Memory | 405 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Fan | GPU Fan 1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Fan | GPU Fan 2 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Control | GPU Fan 1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Control | GPU Fan 2 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Core | 1 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Memory Controller | 10 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Video Engine | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Bus | 19 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Power | 6,51 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Board Power | 9,42 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Voltage | GPU Core Voltage | 0,67 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | D3D Dedicated Memory Used | 1353,52 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | D3D Shared Memory Used | 103,1 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D 3D | 3,15 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Video Decode | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0,03 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Security | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Video Encode | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Optical Flow Accelerator 0 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D JPEG Decode 0 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D VR | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0,38 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Copy | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | D3D Security_1 | 0 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Temperature | GPU Memory Junction | 58 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Total | 16311 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Free | 14713 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | SmallData | GPU Memory Used | 1597 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Load | GPU Memory | 9,8 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Power | GPU Package | 11,8 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Throughput | GPU PCIe Rx | 27327490 |
| GpuNvidia | NVIDIA GeForce RTX 5060 Ti | Throughput | GPU PCIe Tx | 1693696 |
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
| Storage | KINGSTON SNV2S500G | Temperature | Composite Temperature | 58 |
| Storage | KINGSTON SNV2S500G | Temperature | Temperature #2 | 68,85 |
| Storage | KINGSTON SNV2S500G | Temperature | Warning Temperature | 76 |
| Storage | KINGSTON SNV2S500G | Temperature | Critical Temperature | 78 |
| Storage | KINGSTON SNV2S500G | Level | Life | 90 |
| Storage | KINGSTON SNV2S500G | Data | Data Read | 64995 |
| Storage | KINGSTON SNV2S500G | Data | Data Written | 64542 |
| Storage | KINGSTON SNV2S500G | Factor | Power On Count | 2318 |
| Storage | KINGSTON SNV2S500G | Factor | Power On Hours | 3527 |
| Storage | KINGSTON SNV2S500G | Load | Used Space | 84,16 |
| Storage | KINGSTON SNV2S500G | Data | Free Space | 79,21 |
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
| Storage | HS-SSD-WAVE(S) 256G  | Data | Data Read | 3466 |
| Storage | HS-SSD-WAVE(S) 256G  | Data | Data Written | 1850 |
| Storage | HS-SSD-WAVE(S) 256G  | Factor | Power On Count | 758 |
| Storage | HS-SSD-WAVE(S) 256G  | Factor | Power On Hours | 2781 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Used Space | 89,43 |
| Storage | HS-SSD-WAVE(S) 256G  | Data | Free Space | 27,07 |
| Storage | HS-SSD-WAVE(S) 256G  | Data | Total Space | 256,06 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Read Activity | 0 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Write Activity | 0 |
| Storage | HS-SSD-WAVE(S) 256G  | Load | Total Activity | 100 |
| Storage | HS-SSD-WAVE(S) 256G  | Throughput | Read Rate | (sin lectura) |
| Storage | HS-SSD-WAVE(S) 256G  | Throughput | Write Rate | (sin lectura) |
| Storage | TOSHIBA MQ04ABB400 | Temperature | Temperature | 35 |
| Storage | TOSHIBA MQ04ABB400 | Factor | Power On Count | 1576 |
| Storage | TOSHIBA MQ04ABB400 | Factor | Power On Hours | 12544 |
| Storage | TOSHIBA MQ04ABB400 | Load | Used Space | 5,78 |
| Storage | TOSHIBA MQ04ABB400 | Data | Free Space | 3769,65 |
| Storage | TOSHIBA MQ04ABB400 | Data | Total Space | 4000,79 |
| Storage | TOSHIBA MQ04ABB400 | Load | Read Activity | 0 |
| Storage | TOSHIBA MQ04ABB400 | Load | Write Activity | 0 |
| Storage | TOSHIBA MQ04ABB400 | Load | Total Activity | 100 |
| Storage | TOSHIBA MQ04ABB400 | Throughput | Read Rate | (sin lectura) |
| Storage | TOSHIBA MQ04ABB400 | Throughput | Write Rate | (sin lectura) |
| Storage | WDC WD50NDZW-11A8JS1 | Temperature | Temperature | 51 |
| Storage | WDC WD50NDZW-11A8JS1 | Factor | Power On Count | 1564 |
| Storage | WDC WD50NDZW-11A8JS1 | Factor | Power On Hours | 31911 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Used Space | 71,02 |
| Storage | WDC WD50NDZW-11A8JS1 | Data | Free Space | 1449,51 |
| Storage | WDC WD50NDZW-11A8JS1 | Data | Total Space | 5000,95 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Read Activity | 0 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Write Activity | 0 |
| Storage | WDC WD50NDZW-11A8JS1 | Load | Total Activity | 100 |
| Storage | WDC WD50NDZW-11A8JS1 | Throughput | Read Rate | (sin lectura) |
| Storage | WDC WD50NDZW-11A8JS1 | Throughput | Write Rate | (sin lectura) |
| Storage | ST2000DM008-2FR102 | Temperature | Temperature | 45 |
| Storage | ST2000DM008-2FR102 | Factor | Power On Count | 4520 |
| Storage | ST2000DM008-2FR102 | Factor | Power On Hours | 17161 |
| Storage | ST2000DM008-2FR102 | Load | Used Space | -922153000 |
| Storage | ST2000DM008-2FR102 | Data | Free Space | 18446740000 |
| Storage | ST2000DM008-2FR102 | Data | Total Space | 2000,4 |
| Storage | ST2000DM008-2FR102 | Load | Read Activity | 0 |
| Storage | ST2000DM008-2FR102 | Load | Write Activity | 0 |
| Storage | ST2000DM008-2FR102 | Load | Total Activity | 100 |
| Storage | ST2000DM008-2FR102 | Throughput | Read Rate | (sin lectura) |
| Storage | ST2000DM008-2FR102 | Throughput | Write Rate | (sin lectura) |
