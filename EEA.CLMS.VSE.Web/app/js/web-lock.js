/*
Known Blazor issue in .NET 8 - Chrome and Edge put tabs to sleep when inactive, causing Blazor to lose connection
Need to hold a web lock to ensure the tab does not go to sleep
https://stackoverflow.com/a/76940400
*/

$(function () {
    var lockResolver;
    if (navigator && navigator.locks && navigator.locks.request) {
        const promise = new Promise((res) => {
            lockResolver = res;
        });

        navigator.locks.request('clms_app_lock', { mode: "shared" }, () => {
            return promise;
        });
    }
});