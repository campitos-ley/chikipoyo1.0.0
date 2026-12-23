using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;
using static GeneracionAlumno;

public class AlumnoApiClient : MonoBehaviour
{
    private const string Endpoint = "http://localhost:8080/api/public/alumnos";

    public void PostAlumno(GeneracionAlumno.Alumno alumno)
    {
        PostAlumno(alumno, null);
    }

    public void PostAlumno(GeneracionAlumno.Alumno alumno, Action onCompleted)
    {
        if (alumno == null)
        {
            Debug.LogError("No se puede enviar un alumno nulo.", this);
            onCompleted?.Invoke();
            return;
        }

        StartCoroutine(PostAlumnoCoroutine(alumno, onCompleted));
    }

    private IEnumerator PostAlumnoCoroutine(Alumno alumno, Action onCompleted)
    {
        var json = JsonUtility.ToJson(alumno);
        var body = Encoding.UTF8.GetBytes(json);

        using (var request = new UnityWebRequest(Endpoint, UnityWebRequest.kHttpVerbPOST))
        {
            request.timeout = 10;
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                Debug.LogError(
                    $"Error al enviar el alumno ({request.responseCode}): {request.error}\n{request.downloadHandler.text}",
                    this);
                onCompleted?.Invoke();
                yield break;
            }

            Debug.Log($"Alumno enviado correctamente. Respuesta: {request.downloadHandler.text}", this);
            onCompleted?.Invoke();
        }
    }
}
