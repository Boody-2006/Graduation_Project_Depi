(() => {
    const area = document.getElementById("notificationArea");
    if (!area || typeof signalR === "undefined") return;

    const bell = document.getElementById("notificationBell");
    const badge = document.getElementById("notificationUnreadCount");
    const panel = document.getElementById("notificationPanel");
    const list = document.getElementById("notificationList");
    const token = area.querySelector(
        'input[name="__RequestVerificationToken"]'
    )?.value;

    function setUnreadCount(count) {
        const safeCount = Math.max(0, Number(count) || 0);
        badge.textContent = safeCount > 99 ? "99+" : String(safeCount);
        badge.hidden = safeCount === 0;
        badge.dataset.count = String(safeCount);
    }

    function createNotificationRow(notification) {
        const row = document.createElement("article");
        row.className = notification.isRead
            ? "notification-item"
            : "notification-item notification-unread";
        row.dataset.id = notification.id;
        row.dataset.unread = String(!notification.isRead);

        const title = document.createElement("strong");
        title.textContent = notification.title;

        const message = document.createElement("p");
        message.textContent = notification.message;

        const date = document.createElement("small");
        date.textContent = new Date(notification.createdAt).toLocaleString();

        row.append(title, message, date);

        if (!notification.isRead) {
            const markReadButton = document.createElement("button");
            markReadButton.type = "button";
            markReadButton.textContent = "Mark as read";

            markReadButton.addEventListener("click", async () => {
                if (!token) return;

                const response = await fetch(
                    `/notifications/${notification.id}/read`,
                    {
                        method: "POST",
                        credentials: "same-origin",
                        headers: {
                            "RequestVerificationToken": token
                        }
                    }
                );

                if (!response.ok) return;

                row.classList.remove("notification-unread");
                row.dataset.unread = "false";
                markReadButton.remove();

                const currentCount = Number(badge.dataset.count || "0");
                setUnreadCount(currentCount - 1);
            });

            row.append(markReadButton);
        }

        return row;
    }

    async function loadNotifications() {
        try {
            const response = await fetch("/notifications/recent?take=10");

            if (!response.ok) {
                throw new Error("Could not load notifications.");
            }

            const notifications = await response.json();
            list.replaceChildren();

            if (notifications.length === 0) {
                list.textContent = "No notifications yet.";
                return;
            }

            notifications.forEach(notification => {
                list.append(createNotificationRow(notification));
            });
        } catch (error) {
            console.error(error);
            list.textContent = "Could not load notifications.";
        }
    }

    async function loadUnreadCount() {
        try {
            const response = await fetch("/notifications/unread-count");

            if (!response.ok) {
                throw new Error("Could not load unread count.");
            }

            const result = await response.json();
            setUnreadCount(result.count);
        } catch (error) {
            console.error(error);
        }
    }

    bell.addEventListener("click", async () => {
        const opening = panel.hidden;
        panel.hidden = !opening;
        bell.setAttribute("aria-expanded", String(opening));

        if (opening) {
            await loadNotifications();
        }
    });

    document.addEventListener("click", event => {
        if (!area.contains(event.target)) {
            panel.hidden = true;
            bell.setAttribute("aria-expanded", "false");
        }
    });

    const connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .build();

    connection.on("ReceiveNotification", async () => {
        await loadNotifications();
        await loadUnreadCount();
    });

    connection.onreconnected(async () => {
        await loadNotifications();
        await loadUnreadCount();
    });

    loadNotifications();
    loadUnreadCount();

    connection.start().catch(error => {
        console.error("SignalR connection failed:", error);
    });
})();