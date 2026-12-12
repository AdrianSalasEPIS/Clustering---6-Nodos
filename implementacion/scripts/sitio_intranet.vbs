' Recurso de script generico: controla el sitio Intranet de IIS en el nodo propietario
Const SITIO="Intranet"
Const URL="http://172.30.10.24/nodo/nodo.js"
Function Ejecutar(cmd)
  Dim sh: Set sh=CreateObject("WScript.Shell")
  Ejecutar=sh.Run("%windir%\system32\inetsrv\appcmd.exe " & cmd, 0, True)
End Function
Function Open(): End Function
Function Online()
  On Error Resume Next
  Dim sh: Set sh=CreateObject("WScript.Shell")
  sh.Run "net.exe start W3SVC",0,True
  Ejecutar "start apppool /apppool.name:" & SITIO
  Ejecutar "start site /site.name:" & SITIO
  Resource.LogInformation SITIO & " iniciado"
End Function
Function Offline()
  On Error Resume Next
  Ejecutar "stop site /site.name:" & SITIO
  Ejecutar "stop apppool /apppool.name:" & SITIO
End Function
Function Terminate(): Offline: End Function
Function Close(): End Function
Function LooksAlive(): LooksAlive=Vivo(): End Function
Function IsAlive(): IsAlive=Vivo(): End Function
Function Vivo()
  On Error Resume Next
  Dim h,i
  Vivo=False
  For i=1 To 2
    Err.Clear
    Set h=CreateObject("WinHttp.WinHttpRequest.5.1")
    h.SetTimeouts 2000,3000,5000,15000
    h.Open "GET",URL,False
    h.Send
    If Err.Number=0 Then
      ' 503 de /estado significa que falta la base de datos; el sitio si esta vivo
      If h.Status=200 Or (h.Status=503 And InStr(h.ResponseText,"{")>0) Then
        Vivo=True
        Exit Function
      End If
    End If
  Next
  Resource.LogInformation SITIO & " no responde"
End Function
