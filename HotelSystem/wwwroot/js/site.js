// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

document.addEventListener("DOMContentLoaded", () =>
{
    const body = document.querySelector('body');
    const calendarIn = document.querySelector('input[name="checkIn"]');
    const calendarOut = document.querySelector('input[name="checkOut"]');
    calendarOut.addEventListener('change', () =>
    {
        calendarIn.max = calendarOut.value;
    })

    calendarIn.addEventListener('change', () => {
        calendarOut.min = calendarIn.value;
    })
})

