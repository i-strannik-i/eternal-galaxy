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
        label(screen, "Проверяет DNS, HTTPS и вход на сервер Eternal Galaxy с этой сети.");
        server = new EditText(this);
        server.setSingleLine(true);
        server.setInputType(InputType.TYPE_CLASS_TEXT | InputType.TYPE_TEXT_VARIATION_URI);
        server.setText(DEFAULT_ORIGIN);
        screen.addView(server);
        run = button(screen, "Проверить", v -> test());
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
        StringBuilder log = new StringBuilder("Eternal Galaxy · Android Connection Check 1.0\n");
        String stage = "DNS";
        log.append(Instant.now()).append("\nAndroid API ").append(Build.VERSION.SDK_INT)
                .append(" · ").append(network).append("\n").append(target).append("\n");

        try {
            long dnsStart = System.nanoTime();
            InetAddress[] addresses = InetAddress.getAllByName(target.getHost());
            int ipv6 = 0;
            for (InetAddress address : addresses) if (address instanceof Inet6Address) ipv6++;
            log.append("DNS: IPv4=").append(addresses.length - ipv6).append(", IPv6=").append(ipv6)
                    .append(", ").append(elapsed(dnsStart)).append(" мс\n");
            stage = "HTTPS /health";
            Reply health = request(target.resolve("/health"), null, null);
            health.record(log, stage);
            if (health.code != 200) return log.append("Остановлено: сервер не подтвердил готовность.").toString();
            JSONObject availability = new JSONObject(health.body);
            if (!"ok".equals(availability.optString("status"))
                    || !"nickname".equals(availability.optString("authMode"))
                    || !"alpha".equals(availability.optString("authStage"))) {
                return log.append("Остановлено: ответ не соответствует серверу Alpha.").toString();
            }

            stage = "HTTPS /characters без сессии";
            Reply access = request(target.resolve("/characters"), null, null);
            access.record(log, stage);
            if (access.code != 401) return log.append("Остановлено: ожидается HTTP 401 без сессии.").toString();

            stage = "HTTPS /auth/alpha/register";
            byte[] deviceKey = new byte[32];
            RANDOM.nextBytes(deviceKey);
            String nickname = "Probe " + (100_000_000 + RANDOM.nextInt(900_000_000));
            JSONObject registration = new JSONObject().put("nickname", nickname)
                    .put("deviceKey", Base64.getUrlEncoder().withoutPadding().encodeToString(deviceKey));
            Reply login = request(target.resolve("/auth/alpha/register"), registration, null);
            login.record(log, stage);
            if (login.code != 200) return log.append("Остановлено: тестовый вход отклонён.").toString();
            String session = new JSONObject(login.body).optString("token");
            if (session.isEmpty()) return log.append("Остановлено: в ответе нет игровой сессии.").toString();

            stage = "HTTPS /characters с сессией";
            Reply characters = request(target.resolve("/characters"), null, session);
            characters.record(log, stage);
            if (characters.code != 200 || new JSONObject(characters.body).optJSONArray("characters") == null) {
                return log.append("Остановлено: список персонажей не получен.").toString();
            }
            return log.append("Итог: DNS, HTTPS и тестовый вход работают.").toString();
        } catch (Exception ex) {
            log.append(stage).append(": ");
            for (Throwable cause = ex; cause != null; cause = cause.getCause()) {
                if (cause != ex) log.append(" → ");
                log.append(cause.getClass().getSimpleName());
            }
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
        long start = System.nanoTime();
        HttpsURLConnection http = (HttpsURLConnection) address.toURL().openConnection();
        try {
            http.setConnectTimeout(12_000);
            http.setReadTimeout(12_000);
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
                http.setFixedLengthStreamingMode(json.length);
                try (OutputStream out = http.getOutputStream()) { out.write(json); }
            }
            int status = http.getResponseCode();
            String cipher = http.getCipherSuite();
            String content = "";
            if (status >= 200 && status < 300) {
                try (InputStream input = http.getInputStream(); ByteArrayOutputStream buffer = new ByteArrayOutputStream()) {
                    byte[] chunk = new byte[4096];
                    for (int size; (size = input.read(chunk)) != -1;) {
                        if (buffer.size() + size > 65_536) throw new java.io.IOException("Response too large");
                        buffer.write(chunk, 0, size);
                    }
                    content = new String(buffer.toByteArray(), StandardCharsets.UTF_8);
                }
            }
            return new Reply(status, content, cipher, elapsed(start));
        } finally {
            http.disconnect();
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
