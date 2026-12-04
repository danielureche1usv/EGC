#version 330 core

in vec3 vWorldPos;
in vec3 vNormal;
in vec3 vBase;

uniform vec3 uLightPos;
uniform vec3 uLightColor;
uniform vec3 uViewPos;
uniform vec3 uAttenuation;
uniform bool uBlinn;

uniform float uKa;
uniform float uKd;
uniform float uKs;
uniform float uShininess;

out vec4 FragColor;

void main()
{
    vec3 N = normalize(vNormal);
    vec3 toLight = uLightPos - vWorldPos;
    float d = length(toLight);
    vec3 L = toLight / d;
    vec3 V = normalize(uViewPos - vWorldPos);

    float attenuation = 1.0 / (uAttenuation.x + uAttenuation.y * d + uAttenuation.z * d * d);

    float diffuse = max(dot(N, L), 0.0);
    float specular = 0.0;
    if (diffuse > 0.0)
    {
        if (uBlinn)
        {
            vec3 H = normalize(L + V);
            specular = pow(max(dot(N, H), 0.0), 4.0 * uShininess);
        }
        else
        {
            vec3 R = reflect(-L, N);
            specular = pow(max(dot(R, V), 0.0), uShininess);
        }
    }

    vec3 color = uKa * vBase
               + attenuation * (uKd * diffuse * vBase * uLightColor + uKs * specular * uLightColor);

    FragColor = vec4(color, 1.0);
}
