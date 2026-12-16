// Brighter mantiene estado estatico entre hosts: varias WebApplicationFactory en paralelo
// producen 500 intermitentes. Se serializa la ejecucion (cada clase sigue usando su propia BD).
[assembly: CollectionBehavior(DisableTestParallelization = true)]
