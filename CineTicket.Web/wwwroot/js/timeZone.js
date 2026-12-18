window.cineTicket = {
    getTimeZoneId: () => Intl.DateTimeFormat().resolvedOptions().timeZone || "UTC"
};
