package com.eternalgalaxy.connectioncheck;

import android.app.Activity;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.Intent;
import android.net.ConnectivityManager;
import android.net.NetworkCapabilities;
import android.net.Uri;
import android.os.Build;
import android.os.Bundle;
import android.text.InputType;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;

import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.net.Inet6Address;
import java.net.InetAddress;
import java.net.URI;
import java.nio.charset.StandardCharsets;
import java.security.SecureRandom;
import java.time.Instant;
import java.util.Base64;
import java.util.concurrent.TimeUnit;
import javax.net.ssl.HttpsURLConnection;

public final class MainActivity extends Activity {
    private static final String DEFAULT_ORIGIN = "https://salvation-beginning-mil-discovery.trycloudflare.com";
    private static final String REPOSITORY = "i-strannik-i/eternal-galaxy";
    private static final String ISSUE_API = "https://api.github.com/repos/" + REPOSITORY + "/issues";
    private static final SecureRandom RANDOM = new SecureRandom();

    private EditText server, token;
    private Button run, publish, share, web;
    private TextView result, feedback;
    private String report;
    private boolean sent;

    @Override public void onCreate(Bundle bundle) {
        super.onCreate(bundle);
        ScrollView scroll = new ScrollView(this);
        LinearLayout screen = new LinearLayout(this);
        screen.setOrientation(LinearLayout.VERTICAL);
        int inset = (int) (18 * getResources().getDisplayMetrics().density);
        screen.setPadding(inset, inset, inset, inset);
        scroll.addView(screen);
        setContentView(scroll);

        TextView title = label(screen, "Проверка соединения");
        title.setTextSize(25);
        label(screen, "Проверяет сеть, вход, персонажа, игровой мир и повторное подключение.");
        server = new EditText(this);
        server.setSingleLine(true);
        server.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_URI);
        server.setText(DEFAULT_ORIGIN);
        screen.addView(server);
        run = button(screen, "Полная проверка", v -> test());
        feedback = label(screen, "");
        result = label(screen, "Результат появится здесь.");
        result.setTextIsSelectable(true);

        label(screen, "Для автоматического отчёта укажите токен GitHub с Issues: write для репозитория игры. Токен используется только для отправки.");
        token = new EditText(this);
        token.setHint("Токен GitHub (необязательно)");
        token.setSingleLine(true);
        token.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_PASSWORD);
        token.setSaveEnabled(false);
        token.setImportantForAutofill(View.IMPORTANT_FOR_AUTOFILL_NO);
        screen.addView(token);
        publish = button(screen, "Отправить отчёт в GitHub", v -> send());
        web = button(screen, "Открыть отчёт в GitHub без токена", v -> openDraft());
        share = button(screen, "Скопировать отчёт", v -> {
            ClipboardManager clipboard = getSystemService(ClipboardManager.class);
            if (report != null && clipboard != null) {
                clipboard.setPrimaryClip(ClipData.newPlainText("Eternal Galaxy", report));
                feedback.setText("Отчёт скопирован.");
            }
        });
        setBusy(false);
    }

    private TextView label(LinearLayout container, String text) {
        TextView view = new TextView(this);
        view.setTextSize(16);
        view.setText(text);
        view.setPadding(0, 10, 0, 10);
        container.addView(view);
        return view;
    }

    private Button button(LinearLayout container, String text, View.OnClickListener action) {
        Button view = new Button(this);
        view.setText(text);
        view.setAllCaps(false);
        view.setOnClickListener(action);
        container.addView(view);
        return view;
    }

    private void setBusy(boolean busy) {
        run.setEnabled(!busy);
        publish.setEnabled(!busy && report != null && !sent);
        web.setEnabled(!busy && report != null && !sent);
        share.setEnabled(!busy && report != null);
    }

    private static URI origin(String raw) {
        URI target = URI.create(raw.trim());
        String path = target.getRawPath();
        if (!"https".equals(target.getScheme()) || target.getHost() == null
                || target.getUserInfo() != null || target.getRawQuery() != null || target.getRawFragment() != null
                || (!"".equals(path) && !"/".equals(path))) {
            throw new IllegalArgumentException();
        }
        return target.resolve("/");
    }

    private void test() {
        URI target;
        try {
            target = origin(server.getText().toString());
        } catch (IllegalArgumentException ex) {
            feedback.setText("Укажите корневой адрес HTTPS без пути.");
            return;
        }
        String githubKey = readToken();
        sent = false;
        report = null;
        result.setText("");
        setBusy(true);
        feedback.setText("Проверяем соединение…");
        String network = networkType();
        new Thread(() -> {
            String observed = probe(target, network);
            runOnUiThread(() -> {
                report = observed;
                result.setText(report);
                feedback.setText("Проверка завершена. Отчёт готов.");
                setBusy(false);
                if (!githubKey.isEmpty()) publishReport(githubKey);
            });
        }, "galaxy-connection-probe").start();
    }

    private String networkType() {
        ConnectivityManager manager = getSystemService(ConnectivityManager.class);
        NetworkCapabilities capabilities = manager == null ? null : manager.getNetworkCapabilities(manager.getActiveNetwork());
        if (capabilities == null) return "нет активной сети";
        if (capabilities.hasTransport(NetworkCapabilities.TRANSPORT_VPN)) return "VPN";
        if (capabilities.hasTransport(NetworkCapabilities.TRANSPORT_WIFI)) return "Wi-Fi";
        if (capabilities.hasTransport(NetworkCapabilities.TRANSPORT_CELLULAR)) return "мобильная сеть";
        return "другая сеть";
    }

    private static String probe(URI target, String network) {
        Checklist check = new Checklist(target, network);
        try {
            long dnsStart = System.nanoTime();
            InetAddress[] addresses = InetAddress.getAllByName(target.getHost());
            int ipv6 = 0;
            for (InetAddress address : addresses) if (address instanceof Inet6Address) ipv6++;
            check.note("DNS: IPv4=" + (addresses.length - ipv6) + ", IPv6=" + ipv6 + ", "
                    + elapsed(dnsStart) + " мс");
            check.tls(addresses, false);
            check.tls(addresses, true);
        } catch (Exception ex) {
            check.fail("DNS", ex.getClass().getSimpleName());
        }

        Reply health = check.step("Готовность Alpha", "/health", null, null, 200);
        JSONObject info = check.json(health);
        boolean alpha = "ok".equals(info.optString("status"))
                && "nickname".equals(info.optString("authMode")) && "alpha".equals(info.optString("authStage"));
        if (!alpha) check.fail("Профиль сервера", "ожидается Alpha с входом по нику");

        check.step("Доступ без сессии", "/characters", null, null, 401);
        if (!alpha) {
            check.note("Вход и связанные проверки пропущены: профиль Alpha не подтверждён.");
            return check.summary();
        }

        check.step("POST с пустой формой", "/auth/alpha/register", new JSONObject(), null, 400);
        try {
            byte[] deviceKey = new byte[32];
            RANDOM.nextBytes(deviceKey);
            String nickname = "Probe " + (100_000_000 + RANDOM.nextInt(900_000_000));
            JSONObject registration = new JSONObject().put("nickname", nickname)
                    .put("deviceKey", Base64.getUrlEncoder().withoutPadding().encodeToString(deviceKey));
            String session = check.login(registration, false);
            if (session.isEmpty()) session = check.login(registration, true);
            if (session.isEmpty()) {
                check.note("Персонаж, игровой мир, рынок, Эскин, верфь и выход пропущены: сессия не получена.");
                return check.summary();
            }

            check.step("Список персонажей", "/characters", null, session, 200);
            check.step("Карта Гелиоса", "/system/helios", null, session, 200);
            check.step("Трафик Гелиоса", "/system/helios/traffic", null, session, 200);
            JSONObject player = new JSONObject().put("name", "Diag " + (100_000_000 + RANDOM.nextInt(900_000_000)))
                    .put("female", false).put("complexion", 0).put("uniform", 0).put("background", 0);
            Reply creation = check.step("Создание тестового персонажа", "/characters", player, session, 201);
            String character = check.json(creation).optString("id");
            if (character.matches("[0-9a-fA-F-]{36}")) {
                String path = "/characters/" + character;
                JSONObject arrival = new JSONObject().put("stream", java.util.UUID.randomUUID().toString())
                        .put("sequence", 1).put("x", 0).put("z", -13).put("yaw", 180).put("visible", false);
                check.step("Подключение к району прибытия", path + "/world/arrival", arrival, session, 200);
                check.step("Рынок", path + "/market", null, session, 200);
                check.step("Поручения Эскина", path + "/eskin/agents", null, session, 200);
                check.step("Каталог верфи", path + "/ship-production/catalog", null, session, 200);
                check.step("Реестр кораблей", path + "/ships", null, session, 200);
                check.step("Грузовые рейсы", path + "/meridian/logistics", null, session, 200);
            } else {
                check.note("Подключение к району и запросы персонажа пропущены: персонаж не создан.");
            }

            check.step("Завершение сессии", "/auth/logout", new JSONObject(), session, 204);
            check.step("Проверка закрытой сессии", "/characters", null, session, 401);
            String restored = check.login(registration, true);
            if (!restored.isEmpty()) {
                Reply list = check.step("Список после повторного входа", "/characters", null, restored, 200);
                if (!character.isEmpty() && (list == null || !list.body.contains(character))) {
                    check.fail("Повторный вход", "тестовый персонаж не найден");
                }
                check.step("Закрытие повторной сессии", "/auth/logout", new JSONObject(), restored, 204);
            }
        } catch (Exception ex) {
            check.fail("Обработка ответа", ex.getClass().getSimpleName());
        }
        return check.summary();
    }

    private static final class Checklist {
        private final URI target;
        private final StringBuilder log = new StringBuilder("Eternal Galaxy · Android Connection Check 1.1\n");
        private final long started = System.nanoTime();
        private int errors;

        Checklist(URI target, String network) {
            this.target = target;
            log.append(Instant.now()).append("\nAndroid API ").append(Build.VERSION.SDK_INT)
                    .append(" · ").append(network).append("\n").append(target).append("\n");
        }

        void note(String text) { log.append(text).append("\n"); }

        void fail(String name, String details) {
            errors++;
            note(name + " · сбой: " + details);
        }

        void tls(InetAddress[] addresses, boolean ipv6) {
            String name = ipv6 ? "TLS напрямую по IPv6" : "TLS напрямую по IPv4";
            for (InetAddress address : addresses) {
                if ((address instanceof Inet6Address) != ipv6) continue;
                try (java.net.Socket tcp = new java.net.Socket()) {
                    long start = System.nanoTime();
                    int port = target.getPort() < 0 ? 443 : target.getPort();
                    tcp.connect(new java.net.InetSocketAddress(address, port), 3500);
                    tcp.setSoTimeout(4500);
                    long tcpTime = elapsed(start);
                    javax.net.ssl.SSLSocketFactory factory =
                            (javax.net.ssl.SSLSocketFactory) javax.net.ssl.SSLSocketFactory.getDefault();
                    try (javax.net.ssl.SSLSocket tls =
                                 (javax.net.ssl.SSLSocket) factory.createSocket(tcp, target.getHost(), port, true)) {
                        javax.net.ssl.SSLParameters params = tls.getSSLParameters();
                        params.setEndpointIdentificationAlgorithm("HTTPS");
                        tls.setSSLParameters(params);
                        tls.startHandshake();
                        note(name + ": TCP " + tcpTime + " мс, " + tls.getSession().getProtocol()
                                + ", всего " + elapsed(start) + " мс");
                    }
                } catch (Exception ex) {
                    note(name + ": " + ex.getClass().getSimpleName() + " (основной HTTPS проверяется отдельно)");
                }
                return;
            }
            note(name + ": DNS не выдал адрес этого семейства");
        }

        Reply step(String name, String route, JSONObject payload, String token, int expected) {
            return step(name, route, payload, token, expected, false);
        }

        Reply step(String name, String route, JSONObject payload, String token, int expected, boolean buffered) {
            if (elapsed(started) > 160_000) {
                fail(name, "достигнут лимит времени теста");
                return null;
            }
            try {
                Reply result = request(target.resolve(route), payload, token, buffered);
                result.record(log, name + " · " + route);
                if (result.code == expected) return result;
                fail(name, "ожидался HTTP " + expected);
            } catch (HttpFailure ex) {
                errors++;
                ex.record(log, name + " · " + route);
            } catch (Exception ex) {
                fail(name, ex.getClass().getSimpleName());
            }
            return null;
        }

        JSONObject json(Reply reply) {
            if (reply != null) {
                try { return new JSONObject(reply.body); }
                catch (org.json.JSONException ex) { fail("Ответ сервера", "ожидался JSON"); }
            }
            return new JSONObject();
        }

        String login(JSONObject payload, boolean buffered) {
            String name = buffered ? "Вход · буферизация / Connection: close" : "Вход · фиксированная длина";
            return json(step(name, "/auth/alpha/register", payload, null, 200, buffered)).optString("token");
        }

        String summary() {
            note("Итог: " + (errors == 0 ? "ошибок на пути входа не обнаружено."
                    : "зафиксировано сбоев основных шагов: " + errors + ". Подробности выше."));
            return log.toString();
        }
    }


    private String readToken() {
        String key = token.getText().toString().trim();
        token.setText("");
        return key;
    }

    private void send() {
        String key = readToken();
        if (key.isEmpty()) {
            feedback.setText("Введите токен или откройте готовый отчёт в GitHub.");
            return;
        }
        publishReport(key);
    }

    private void publishReport(String key) {
        if (report == null) return;
        String snapshot = report;
        feedback.setText("Отправляем отчёт в GitHub…");
        setBusy(true);
        new Thread(() -> {
            String message;
            boolean published = false;
            try {
                JSONObject issue = new JSONObject().put("title", "Android · проверка соединения")
                        .put("body", markdown(snapshot));
                Reply reply = request(URI.create(ISSUE_API), issue, key);
                published = reply.code == 201;
                message = published ? "Отчёт опубликован: " + new JSONObject(reply.body).getString("html_url")
                        : "GitHub вернул HTTP " + reply.code + ". Отчёт можно скопировать.";
            } catch (Exception ex) {
                message = "Ошибка отправки: " + ex.getClass().getSimpleName() + ". Отчёт можно скопировать.";
            }
            String status = message;
            boolean success = published;
            runOnUiThread(() -> {
                sent = success;
                feedback.setText(status);
                setBusy(false);
            });
        }, "galaxy-github-report").start();
    }

    private void openDraft() {
        if (report == null) return;
        Uri draft = Uri.parse("https://github.com/" + REPOSITORY + "/issues/new").buildUpon()
                .appendQueryParameter("title", "Android · проверка соединения")
                .appendQueryParameter("body", markdown(report)).build();
        try { startActivity(new Intent(Intent.ACTION_VIEW, draft)); }
        catch (android.content.ActivityNotFoundException ex) { feedback.setText("Браузер недоступен. Отчёт можно скопировать."); }
    }

    private static String markdown(String text) {
        return "Диагностика подключения с Android\n\n    " + text.replace("\n", "\n    ");
    }

    private static long elapsed(long start) {
        return TimeUnit.NANOSECONDS.toMillis(System.nanoTime() - start);
    }

    private static Reply request(URI address, JSONObject payload, String bearer) throws Exception {
        return request(address, payload, bearer, false);
    }

    private static Reply request(URI address, JSONObject payload, String bearer, boolean buffered) throws Exception {
        long start = System.nanoTime();
        String phase = "подготовка соединения";
        HttpsURLConnection http = (HttpsURLConnection) address.toURL().openConnection();
        try {
            http.setConnectTimeout(12_000);
            http.setReadTimeout(buffered ? 25_000 : 12_000);
            if (buffered) http.setRequestProperty("Connection", "close");
            http.setInstanceFollowRedirects(false);
            if (ISSUE_API.equals(address.toString())) {
                http.setRequestProperty("Accept", "application/vnd.github+json");
                http.setRequestProperty("X-GitHub-Api-Version", "2022-11-28");
            }
            if (bearer != null) http.setRequestProperty("Authorization", "Bearer " + bearer);
            if (payload != null) {
                http.setRequestMethod("POST");
                http.setDoOutput(true);
                http.setRequestProperty("Content-Type", "application/json; charset=utf-8");
                byte[] json = payload.toString().getBytes(StandardCharsets.UTF_8);
                if (!buffered) http.setFixedLengthStreamingMode(json.length);
                phase = "открытие POST-потока";
                try (OutputStream out = http.getOutputStream()) {
                    phase = "запись тела POST";
                    out.write(json);
                    phase = "завершение тела POST";
                }
            }
            phase = "ожидание заголовков ответа";
            int status = http.getResponseCode();
            String cipher = http.getCipherSuite();
            String content = "";
            if (status >= 200 && status < 300) {
                phase = "чтение тела ответа";
                try (InputStream input = http.getInputStream(); ByteArrayOutputStream buffer = new ByteArrayOutputStream()) {
                    byte[] chunk = new byte[4096];
                    for (int size; (size = input.read(chunk)) != -1;) {
                        if (buffer.size() + size > 1_048_576) throw new java.io.IOException("Response too large");
                        buffer.write(chunk, 0, size);
                    }
                    content = new String(buffer.toByteArray(), StandardCharsets.UTF_8);
                }
            }
            return new Reply(status, content, cipher, elapsed(start));
        } catch (java.io.IOException ex) {
            throw new HttpFailure(phase, elapsed(start), ex);
        } finally {
            http.disconnect();
        }
    }

    private static final class HttpFailure extends java.io.IOException {
        private final String phase;
        private final long millis;

        HttpFailure(String phase, long millis, java.io.IOException cause) {
            super(cause);
            this.phase = phase;
            this.millis = millis;
        }

        void record(StringBuilder log, String name) {
            log.append(name).append(" · ").append(phase).append(": ").append(millis).append(" мс");
            for (Throwable cause = getCause(); cause != null; cause = cause.getCause()) {
                log.append(" · ").append(cause.getClass().getSimpleName());
            }
            log.append("\n");
        }
    }

    private static final class Reply {
        final int code;
        final String body, cipher;
        final long millis;
        Reply(int code, String body, String cipher, long millis) {
            this.code=code;
            this.body=body;
            this.cipher=cipher;
            this.millis=millis;
        }
        void record(StringBuilder log, String name) {
            log.append(name).append(": HTTP ").append(code).append(", ")
                    .append(millis).append(" мс, ").append(cipher).append("\n");
        }
    }
}
