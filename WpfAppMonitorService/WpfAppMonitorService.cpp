#define _CRT_SECURE_NO_WARNINGS
#include <windows.h>
#include <tlhelp32.h>
#include <stdio.h>
#include <wchar.h>
#include <time.h>

#pragma comment(lib, "advapi32.lib")

// ==== Настройки службы ====
#define SERVICE_NAME        L"WpfAppMonitorService"
#define TARGET_PROCESS_NAME L"YPDan0101.exe"       // имя процесса твоего WPF-приложения
#define LOG_FILE_NAME       L"WpfMonitorLog.txt"
#define CHECK_INTERVAL_MS   5000

SERVICE_STATUS        g_ServiceStatus = { 0 };
SERVICE_STATUS_HANDLE g_StatusHandle = NULL;
HANDLE                g_ServiceStopEvent = INVALID_HANDLE_VALUE;
wchar_t               g_LogFilePath[MAX_PATH] = { 0 };

void InitLogPath()
{
    GetModuleFileNameW(NULL, g_LogFilePath, MAX_PATH);
    wchar_t* lastSlash = wcsrchr(g_LogFilePath, L'\\');
    if (lastSlash != NULL) *(lastSlash + 1) = L'\0';
    wcscat(g_LogFilePath, LOG_FILE_NAME);
}

void WriteLog(const wchar_t* statusMessage, DWORD pid)
{
    FILE* file = _wfopen(g_LogFilePath, L"a+, ccs=UTF-8");
    if (file != NULL)
    {
        time_t rawTime;
        struct tm* timeInfo;
        wchar_t timeBuffer[32];
        time(&rawTime);
        timeInfo = localtime(&rawTime);
        wcsftime(timeBuffer, 32, L"%Y-%m-%d %H:%M:%S", timeInfo);

        if (pid > 0)
            fwprintf(file, L"[%s] %s (PID: %lu)\n", timeBuffer, statusMessage, pid);
        else
            fwprintf(file, L"[%s] %s\n", timeBuffer, statusMessage);

        fclose(file);
    }
}

DWORD FindProcessId(const wchar_t* processName)
{
    DWORD pid = 0;
    HANDLE hSnapshot = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
    if (hSnapshot != INVALID_HANDLE_VALUE)
    {
        PROCESSENTRY32W pe32;
        pe32.dwSize = sizeof(PROCESSENTRY32W);
        if (Process32FirstW(hSnapshot, &pe32))
        {
            do {
                if (_wcsicmp(pe32.szExeFile, processName) == 0)
                {
                    pid = pe32.th32ProcessID;
                    break;
                }
            } while (Process32NextW(hSnapshot, &pe32));
        }
        CloseHandle(hSnapshot);
    }
    return pid;
}

VOID WINAPI ServiceCtrlHandler(DWORD CtrlCode)
{
    if (CtrlCode == SERVICE_CONTROL_STOP &&
        g_ServiceStatus.dwCurrentState == SERVICE_RUNNING)
    {
        g_ServiceStatus.dwControlsAccepted = 0;
        g_ServiceStatus.dwCurrentState = SERVICE_STOP_PENDING;
        SetServiceStatus(g_StatusHandle, &g_ServiceStatus);
        SetEvent(g_ServiceStopEvent);
    }
}

DWORD WINAPI ServiceWorkerThread(LPVOID lpParam)
{
    DWORD lastPid = 0;
    int wasEverRunning = 0;
    int isCurrentlyRunning = 0;

    WriteLog(L"Служба мониторинга запущена.", 0);

    while (WaitForSingleObject(g_ServiceStopEvent, CHECK_INTERVAL_MS) == WAIT_TIMEOUT)
    {
        DWORD currentPid = FindProcessId(TARGET_PROCESS_NAME);
        if (currentPid != 0)
        {
            if (!isCurrentlyRunning && wasEverRunning)
                WriteLog(L"ПЕРЕЗАПУЩЕНО", currentPid);
            else if (isCurrentlyRunning && currentPid != lastPid)
                WriteLog(L"ПЕРЕЗАПУЩЕНО", currentPid);
            else
                WriteLog(L"ЗАПУЩЕНО", currentPid);

            isCurrentlyRunning = 1;
            wasEverRunning = 1;
            lastPid = currentPid;
        }
        else
        {
            WriteLog(L"НЕ ЗАПУЩЕНО", 0);
            isCurrentlyRunning = 0;
            lastPid = 0;
        }
    }

    WriteLog(L"Служба мониторинга остановлена.", 0);
    return ERROR_SUCCESS;
}

VOID WINAPI ServiceMain(DWORD argc, LPTSTR* argv)
{
    InitLogPath();
    g_StatusHandle = RegisterServiceCtrlHandlerW(SERVICE_NAME, ServiceCtrlHandler);
    if (!g_StatusHandle) return;

    g_ServiceStatus.dwServiceType = SERVICE_WIN32_OWN_PROCESS;
    g_ServiceStatus.dwCurrentState = SERVICE_START_PENDING;
    SetServiceStatus(g_StatusHandle, &g_ServiceStatus);

    g_ServiceStopEvent = CreateEvent(NULL, TRUE, FALSE, NULL);
    if (!g_ServiceStopEvent)
    {
        g_ServiceStatus.dwCurrentState = SERVICE_STOPPED;
        SetServiceStatus(g_StatusHandle, &g_ServiceStatus);
        return;
    }

    g_ServiceStatus.dwControlsAccepted = SERVICE_ACCEPT_STOP;
    g_ServiceStatus.dwCurrentState = SERVICE_RUNNING;
    SetServiceStatus(g_StatusHandle, &g_ServiceStatus);

    HANDLE hThread = CreateThread(NULL, 0, ServiceWorkerThread, NULL, 0, NULL);
    if (hThread != NULL)
    {
        WaitForSingleObject(hThread, INFINITE);
        CloseHandle(hThread);
    }

    CloseHandle(g_ServiceStopEvent);
    g_ServiceStatus.dwCurrentState = SERVICE_STOPPED;
    SetServiceStatus(g_StatusHandle, &g_ServiceStatus);
}

int wmain(int argc, wchar_t* argv[])
{
    SERVICE_TABLE_ENTRYW ServiceTable[] = {
        { (LPWSTR)SERVICE_NAME, (LPSERVICE_MAIN_FUNCTIONW)ServiceMain },
        { NULL, NULL }
    };
    StartServiceCtrlDispatcherW(ServiceTable);
    return 0;
}